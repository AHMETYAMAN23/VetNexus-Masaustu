using VetNexus.DataAccess.Seed;

namespace VetNexus.Business;

public interface IDatabaseInitializer
{
    /// <summary>Şemayı günceller; veritabanı boşsa tanımları ve örnek veriyi yükler.</summary>
    void Initialize();

    /// <summary>Bütün verileri siler ve örnek veriyi bugüne göre yeniden üretir.</summary>
    void Reset();
}

internal sealed class DatabaseInitializer(DatabaseSeeder seeder) : IDatabaseInitializer
{
    public void Initialize() => seeder.MigrateAndSeed(Hash, DateOnly.FromDateTime(DateTime.Now));
    public void Reset() => seeder.Reset(Hash, DateOnly.FromDateTime(DateTime.Now));
    private static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);
}
