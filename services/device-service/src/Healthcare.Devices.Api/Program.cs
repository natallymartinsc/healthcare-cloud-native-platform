using Healthcare.Devices.Api.Endpoints;
using Healthcare.Devices.Api.Infrastructure;
using Healthcare.Devices.Application.Devices;
using Healthcare.Devices.Infrastructure;
using Healthcare.Devices.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o =>
{
    o.IncludeScopes = true;
    o.UseUtcTimestamp = true;
    o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
});

var connectionString = builder.Configuration.GetConnectionString("DevicesDb")
    ?? throw new InvalidOperationException("Connection string 'DevicesDb' is not configured.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDeviceInfrastructure(connectionString);
builder.Services.AddScoped<DeviceManagement>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<DeviceDbContext>(tags: ["ready"]);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    // Local/dev convenience only. In staging/prod migrations run as a separate job (ADR-0007).
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DeviceDbContext>().Database.MigrateAsync();
}

app.MapOpenApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
app.MapDeviceEndpoints();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
