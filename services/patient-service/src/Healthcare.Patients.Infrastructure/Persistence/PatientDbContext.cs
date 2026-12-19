using Healthcare.Patients.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace Healthcare.Patients.Infrastructure.Persistence;

public sealed class PatientDbContext(DbContextOptions<PatientDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<PatientHistoryEntry> PatientHistory => Set<PatientHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PatientDbContext).Assembly);
    }
}
