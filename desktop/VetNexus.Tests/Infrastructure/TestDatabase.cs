using Microsoft.Extensions.DependencyInjection;
using VetNexus.Business;

namespace VetNexus.Tests.Infrastructure;

/// <summary>Testlerin paylaştığı, örnek veriyle dolu ayrı veritabanı. Uygulamanın veritabanına dokunmaz.</summary>
public sealed class TestDatabase : IDisposable
{
    // Bağlantı dizesi repoda durmaz; test eden kişi ortam değişkeniyle verir.
    private static readonly string ConnectionString = Environment.GetEnvironmentVariable("VETNEXUS_TEST_CONNECTION")
        ?? throw new InvalidOperationException("VETNEXUS_TEST_CONNECTION ortam değişkenine test veritabanının bağlantı dizesini yazın.");

    /// <summary>Her çalıştırmada yeniden üretilen hesap parolaları.</summary>
    public static readonly string AdminPassword = Guid.NewGuid().ToString("N");
    public static readonly string DemoPassword = Guid.NewGuid().ToString("N");

    public TestDatabase()
    {
        Services = new ServiceCollection().AddVetNexus(ConnectionString, AdminPassword, DemoPassword).BuildServiceProvider();
        Services.GetRequiredService<IDatabaseInitializer>().Reset();
    }

    public ServiceProvider Services { get; }
    public T Get<T>() where T : notnull => Services.GetRequiredService<T>();
    public void Dispose() => Services.Dispose();
}

[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<TestDatabase>
{
    public const string Name = "Veritabanı";
}
