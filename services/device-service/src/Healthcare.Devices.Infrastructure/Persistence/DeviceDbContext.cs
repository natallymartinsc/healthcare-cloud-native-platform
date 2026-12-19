using Healthcare.Devices.Domain.Devices;
using Microsoft.EntityFrameworkCore;

namespace Healthcare.Devices.Infrastructure.Persistence;

public sealed class DeviceDbContext(DbContextOptions<DeviceDbContext> options) : DbContext(options)
{
    public DbSet<Device> Devices => Set<Device>();

    public DbSet<DeviceAssignment> Assignments => Set<DeviceAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // Needed for the exclusion constraint that combines "=" on uuid with "&&" on tstzrange.
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DeviceDbContext).Assembly);
    }
}
