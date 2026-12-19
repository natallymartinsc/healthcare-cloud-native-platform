using Healthcare.Patients.Api.Endpoints;
using Healthcare.Patients.Api.Infrastructure;
using Healthcare.Patients.Application.Patients;
using Healthcare.Patients.Infrastructure;
using Healthcare.Patients.Infrastructure.Persistence;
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

var connectionString = builder.Configuration.GetConnectionString("PatientsDb")
    ?? throw new InvalidOperationException("Connection string 'PatientsDb' is not configured.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPatientInfrastructure(connectionString);
builder.Services.AddScoped<PatientManagement>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<PatientDbContext>(tags: ["ready"]);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    // Local/dev convenience only. In staging/prod migrations run as a separate job (ADR-0007).
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PatientDbContext>().Database.MigrateAsync();
}

app.MapOpenApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
app.MapPatientEndpoints();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
