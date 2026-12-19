using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Healthcare.Patients.Infrastructure.Persistence;

/// <summary>
/// Used only by `dotnet ef` to create migrations. Generating a migration does not connect to the
/// database, so no real host or credentials are needed here.
/// </summary>
internal sealed class DesignTimePatientDbContextFactory : IDesignTimeDbContextFactory<PatientDbContext>
{
    public PatientDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PatientDbContext>().UseNpgsql("Host=localhost;Database=patients").Options);
}
