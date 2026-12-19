using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Healthcare.Gateway.Infrastructure;

/// <summary>Reports a downstream service as unhealthy when its /health/ready does not return 2xx.</summary>
internal sealed class DownstreamHealthCheck(IHttpClientFactory httpClientFactory, Uri readyEndpoint) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = httpClientFactory.CreateClient("health");
            using var response = await client.GetAsync(readyEndpoint, cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : new HealthCheckResult(context.Registration.FailureStatus, $"{readyEndpoint} returned {(int)response.StatusCode}.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, $"{readyEndpoint} is unreachable.", ex);
        }
    }
}
