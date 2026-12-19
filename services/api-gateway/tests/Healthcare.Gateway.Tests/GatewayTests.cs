using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Healthcare.Gateway.Tests;

/// <summary>
/// Runs the gateway against a real in-process HTTP stub (Kestrel on a random port) that echoes
/// what it receives, so routing and header forwarding are tested end to end without Docker.
/// </summary>
public sealed class GatewayTests : IAsyncLifetime
{
    private WebApplication? _stub;
    private WebApplicationFactory<Program>? _gateway;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _stub = builder.Build();
        _stub.MapGet("/health/ready", () => Results.Ok());
        _stub.Map("/{**path}", (HttpContext ctx) => Results.Json(new
        {
            path = ctx.Request.Path.Value,
            query = ctx.Request.QueryString.Value,
            correlationId = ctx.Request.Headers["X-Correlation-ID"].ToString(),
        }));
        await _stub.StartAsync(Ct);
        var stubAddress = _stub.Urls.First();

        _gateway = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ReverseProxy:Clusters:patient-service:Destinations:primary:Address", stubAddress + "/");
            b.UseSetting("ReverseProxy:Clusters:device-service:Destinations:primary:Address", "http://127.0.0.1:1/");
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_stub is not null)
        {
            await _stub.DisposeAsync();
        }
    }

    [Fact]
    public async Task Routes_patient_paths_and_preserves_path_and_query()
    {
        var client = _gateway!.CreateClient();

        var body = await client.GetFromJsonElementAsync("/api/v1/patients/abc/history?x=1");

        Assert.Equal("/api/v1/patients/abc/history", body.GetProperty("path").GetString());
        Assert.Equal("?x=1", body.GetProperty("query").GetString());
    }

    [Fact]
    public async Task Collection_root_without_trailing_segment_is_routed()
    {
        var client = _gateway!.CreateClient();

        var body = await client.GetFromJsonElementAsync("/api/v1/patients");

        Assert.Equal("/api/v1/patients", body.GetProperty("path").GetString());
    }

    [Fact]
    public async Task Valid_client_correlation_id_is_forwarded_and_echoed()
    {
        var client = _gateway!.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/patients");
        request.Headers.Add("X-Correlation-ID", "abc-123");

        using var response = await client.SendAsync(request, Ct);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement;

        Assert.Equal("abc-123", body.GetProperty("correlationId").GetString());
        Assert.Equal("abc-123", response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task Invalid_correlation_id_is_replaced_before_forwarding()
    {
        var client = _gateway!.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/patients");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", "bad value\twith spaces");

        using var response = await client.SendAsync(request, Ct);
        var forwarded = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement.GetProperty("correlationId").GetString();

        Assert.Matches("^[0-9a-f]{32}$", forwarded);
    }

    [Fact]
    public async Task Unknown_route_returns_404_and_readiness_reports_each_dependency()
    {
        var client = _gateway!.CreateClient();

        using var unknown = await client.GetAsync("/api/v1/unknown", Ct);
        using var ready = await client.GetAsync("/health/ready", Ct);
        var report = JsonDocument.Parse(await ready.Content.ReadAsStringAsync(Ct)).RootElement;

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("Healthy", report.GetProperty("dependencies").GetProperty("patient-service").GetProperty("status").GetString());
        Assert.Equal("Unhealthy", report.GetProperty("dependencies").GetProperty("device-service").GetProperty("status").GetString());
    }
}

internal static class HttpClientJsonExtensions
{
    public static async Task<JsonElement> GetFromJsonElementAsync(this HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.Clone();
    }
}
