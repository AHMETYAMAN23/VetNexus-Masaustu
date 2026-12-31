using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business;
using VetNexus.Business.Ai;
using VetNexus.UI.Forms;
using VetNexus.UI.Modules.Field;

namespace VetNexus.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Simgeye üst üste tıklanınca açılan her kopya LocalDB'yi aynı anda başlatmaya çalışır ve örneği bozar;
        // uygulama zaten açıksa onun penceresi öne getirilir.
        using var single = new Mutex(true, SingleInstance.MutexName, out var isFirst);
        if (!isFirst)
        {
            SingleInstance.ActivateRunning();
            return;
        }

        ApplicationConfiguration.Initialize();
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
        Theme.Initialize();
        GlobalExceptionHandler.Register();

        ServiceProvider provider;
        try
        {
            provider = BuildServices();
        }
        catch (MissingSettingException ex)
        {
            Dialogs.Error(null, ex.Message);
            return;
        }

        using var services = provider;
        if (!PrepareDatabase(provider)) return;

        bool loginAgain;
        do
        {
            using (var login = provider.GetRequiredService<LoginForm>())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            using var main = provider.GetRequiredService<MainForm>();
            Application.Run(main);
            loginAgain = main.IsLogout;
        }
        while (loginAgain);
    }

    private static ServiceProvider BuildServices()
    {
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: true).Build();
        var services = new ServiceCollection();
        services.AddVetNexus(Setting("ConnectionStrings:VetNexus"), Setting("Seed:AdminPassword"), Setting("Seed:DemoPassword"), ReadAi(configuration));
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();
        services.AddSingleton<Navigator>();
        services.AddSingleton<FieldSelection>();
        foreach (var page in typeof(Program).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ModulePage)) && !t.IsAbstract))
            services.AddTransient(page);
        return services.BuildServiceProvider();

        string Setting(string key) => configuration[key] is { Length: > 0 } value ? value : throw new MissingSettingException(key);
    }

    /// <summary>Yapay zeka bölümü isteğe bağlıdır; yoksa özellikler kural tabanlı çalışır.</summary>
    private static AiOptions ReadAi(IConfiguration configuration)
    {
        var (section, defaults) = (configuration.GetSection("Ai"), new AiOptions());
        return new AiOptions
        {
            Provider = Enum.TryParse<AiProvider>(section["Provider"], true, out var provider) ? provider : AiProvider.None, OllamaUrl = section["OllamaUrl"] ?? defaults.OllamaUrl,
            OllamaModel = section["OllamaModel"] ?? defaults.OllamaModel, GeminiModel = section["GeminiModel"] ?? "", GeminiApiKey = section["GeminiApiKey"] ?? ""
        };
    }

    /// <summary>İlk açılışta veritabanını kurar ve örnek veriyi yükler.</summary>
    private static bool PrepareDatabase(IServiceProvider provider)
    {
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            provider.GetRequiredService<IDatabaseInitializer>().Initialize();
            return true;
        }
        catch (Exception ex)
        {
            GlobalExceptionHandler.Handle(ex);
            return false;
        }
    }
}

/// <summary>Yerel ayar dosyası yok ya da eksik.</summary>
internal sealed class MissingSettingException(string key) : Exception(
    $"Ayar bulunamadı: {key}\n\nappsettings.example.json dosyasını appsettings.json adıyla kopyalayıp değerleri doldurun.");
