using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business.Messaging;
using VetNexus.DataAccess;
using VetNexus.DataAccess.Seed;

namespace VetNexus.Business;

public static class ServiceRegistration
{
    /// <summary>
    /// Veri erişimini ve bütün iş servislerini kaydeder. <c>IXService</c> arayüzünü uygulayan her <c>XService</c>
    /// sınıfı kendiliğinden bulunur; yeni modül için buraya satır eklemek gerekmez.
    /// </summary>
    public static IServiceCollection AddVetNexus(this IServiceCollection services, string connectionString, string adminPassword, string demoPassword)
    {
        services.AddDataAccess(connectionString, new SeedPasswords(adminPassword, demoPassword));
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IMessageSender, SimulatedMessageSender>();
        services.AddSingleton<Session>();
        services.AddSingleton<ICurrentUser>(p => p.GetRequiredService<Session>());
        services.AddSingleton<ServiceContext>();

        foreach (var type in typeof(ServiceRegistration).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Service", StringComparison.Ordinal)))
        {
            if (type.GetInterface("I" + type.Name) is { } contract) services.AddSingleton(contract, type);
        }

        return services;
    }
}
