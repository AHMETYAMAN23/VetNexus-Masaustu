using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business.Ai;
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
    public static IServiceCollection AddVetNexus(this IServiceCollection services, string connectionString, string adminPassword, string demoPassword,
        AiOptions? ai = null)
    {
        services.AddDataAccess(connectionString, new SeedPasswords(adminPassword, demoPassword));
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IMessageSender, SimulatedMessageSender>();
        AddAi(services, ai ?? new AiOptions());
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

    private static void AddAi(IServiceCollection services, AiOptions options)
    {
        services.AddSingleton<IAiClient>(_ => options.Provider switch
        {
            // Süreyi AiClientBase sınırlar.
            AiProvider.Ollama => new OllamaClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options),
            AiProvider.Gemini => new GeminiClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options),
            _ => new DisabledAiClient()
        });
        services.AddSingleton<AiReader>();
        services.AddSingleton<ExaminationDrafter>();
        services.AddSingleton<DischargeAdviser>();
        services.AddSingleton<TriageAdviser>();
        foreach (var query in typeof(AssistantQuery).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(AssistantQuery)))) services.AddSingleton(typeof(AssistantQuery), query);
    }
}
