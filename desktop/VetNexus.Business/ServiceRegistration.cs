using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetNexus.DataAccess;

namespace VetNexus.Business;

public static class ServiceRegistration
{
    public static IServiceCollection AddVetNexus(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<VetNexusDbContext>(o => o.UseSqlServer(connectionString));
        return services;
    }
}
