using Microsoft.Extensions.DependencyInjection;
using VetNexus.DataAccess.Repositories;

namespace VetNexus.DataAccess;

public static class DataAccessRegistration
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString, Seed.SeedPasswords passwords)
    {
        services.AddDbContextFactory<VetNexusDbContext>(o => o.UseSqlServer(connectionString));
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        services.AddSingleton(passwords);
        services.AddSingleton<Seed.DatabaseSeeder>();
        return services;
    }
}
