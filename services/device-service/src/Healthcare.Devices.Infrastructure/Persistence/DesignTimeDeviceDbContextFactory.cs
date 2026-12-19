using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Healthcare.Devices.Infrastructure.Persistence;

/// <summary>Used only by `dotnet ef` to create migrations; no database connection is made.</summary>
internal sealed class DesignTimeDeviceDbContextFactory : IDesignTimeDbContextFactory<DeviceDbContext>
{
    public DeviceDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DeviceDbContext>().UseNpgsql("Host=localhost;Database=devices").Options);
}
