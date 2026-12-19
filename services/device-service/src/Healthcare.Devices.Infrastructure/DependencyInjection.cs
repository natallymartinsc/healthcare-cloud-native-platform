using Healthcare.Devices.Application.Devices;
using Healthcare.Devices.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Healthcare.Devices.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDeviceInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DeviceDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        return services;
    }
}
