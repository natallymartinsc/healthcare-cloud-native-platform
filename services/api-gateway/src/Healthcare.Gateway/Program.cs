using System.Text.Json;
using Healthcare.Gateway.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o =>
{
    o.IncludeScopes = true;
    o.UseUtcTimestamp = true;
});

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddHttpClient("health", c => c.Timeout = TimeSpan.FromSeconds(3));

// Readiness of the gateway = readiness of each cluster's first destination (enough for Phase 1;
// YARP's active health checks take over when clusters have several destinations).
var health = builder.Services.AddHealthChecks();
foreach (var cluster in builder.Configuration.GetSection("ReverseProxy:Clusters").GetChildren())
{
    var address = cluster.GetSection("Destinations").GetChildren().FirstOrDefault()?["Address"];
    if (address is not null)
    {
        var readyUri = new Uri(new Uri(address), "health/ready");
        health.Add(new HealthCheckRegistration(
            cluster.Key,
            sp => new DownstreamHealthCheck(sp.GetRequiredService<IHttpClientFactory>(), readyUri),
            HealthStatus.Unhealthy,
            ["ready"]));
    }
}

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = c => c.Tags.Contains("ready"),
    ResponseWriter = WriteHealthAsync,
});
app.MapReverseProxy();

await app.RunAsync();

// Per-dependency status makes "which service is down?" answerable from one endpoint.
static Task WriteHealthAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    return context.Response.WriteAsync(JsonSerializer.Serialize(new
    {
        status = report.Status.ToString(),
        dependencies = report.Entries.ToDictionary(e => e.Key, e => new { status = e.Value.Status.ToString(), e.Value.Description }),
    }));
}

/// <summary>Exposed for WebApplicationFactory in tests.</summary>
public partial class Program;
