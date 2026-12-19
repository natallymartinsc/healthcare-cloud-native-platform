using Healthcare.Patients.Application.Patients;
using Healthcare.Patients.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Healthcare.Patients.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPatientInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PatientDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IPatientRepository, PatientRepository>();
        return services;
    }
}
