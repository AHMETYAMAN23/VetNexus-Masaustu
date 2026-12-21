using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business;
using VetNexus.UI.Forms;

namespace VetNexus.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        var services = new ServiceCollection();
        services.AddVetNexus(configuration.GetConnectionString("VetNexus")
            ?? throw new InvalidOperationException("appsettings.json içinde ConnectionStrings:VetNexus tanımlı değil."));
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();

        using var provider = services.BuildServiceProvider();
        Application.Run(provider.GetRequiredService<LoginForm>());
    }
}
