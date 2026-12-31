namespace VetNexus.DataAccess.Seed;

/// <summary>Veritabanını güncel şemaya getirir; boşsa tanımları, kullanıcıları ve örnek kayıtları yükler.</summary>
public class DatabaseSeeder(IDbContextFactory<VetNexusDbContext> contextFactory, SeedPasswords passwords)
{
    /// <param name="hashPassword">Parola özetleyici; BCrypt Business katmanında olduğu için dışarıdan verilir.</param>
    public void MigrateAndSeed(Func<string, string> hashPassword, DateOnly today)
    {
        using var db = contextFactory.CreateDbContext();
        if (db.Database.GetConnectionString() is { } connection) LocalDbGuard.EnsureRunning(connection);
        AttachLeftoverFile(db);
        db.Database.Migrate();
        if (db.Set<User>().Any()) return;
        using var transaction = db.Database.BeginTransaction();
        SeedCatalog(db);
        SeedDemo(db, hashPassword, today);
        transaction.Commit();
    }

    /// <summary>Bütün kayıtları siler ve örnek veriyi verilen tarihe göre yeniden üretir.</summary>
    public void Reset(Func<string, string> hashPassword, DateOnly today)
    {
        using (var db = contextFactory.CreateDbContext()) db.Database.EnsureDeleted();
        MigrateAndSeed(hashPassword, today);
    }

    /// <summary>
    /// LocalDB örneği silinip yeniden oluşunca veritabanı kaydı gider ama .mdf dosyası kullanıcı klasöründe kalır;
    /// bu durumda yeni veritabanı aynı adla oluşturulamaz. Kalan dosya varsa veriyle birlikte geri bağlanır.
    /// </summary>
    private static void AttachLeftoverFile(VetNexusDbContext db)
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString());
        if (!builder.DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(builder.InitialCatalog)) return;
        var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), builder.InitialCatalog + ".mdf");
        if (!File.Exists(file) || db.Database.CanConnect()) return;

        var name = builder.InitialCatalog.Replace("]", "]]");
        builder.InitialCatalog = "master";
        try
        {
            using var connection = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE [{name}] ON (FILENAME = N'{file.Replace("'", "''")}') FOR ATTACH";
            command.ExecuteNonQuery();
            // Az önceki başarısız bağlantı havuzda bekler; temizlenmezse Migrate veritabanını yok sanar.
            Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();
        }
        catch (Microsoft.Data.SqlClient.SqlException)
        {
            // Bağlanamazsa Migrate asıl hatayı gösterir.
        }
    }

    private static void SeedCatalog(VetNexusDbContext db)
    {
        var products = CatalogData.Products();
        db.AddRange(products);
        db.AddRange(CatalogData.Procedures(products.ToDictionary(p => p.Name, p => p.Id)));
        db.AddRange(CatalogData.Breeds());
        db.AddRange(CatalogData.ReproductionParameters());
        db.AddRange(CatalogData.ServicePrices());
        db.AddRange(LabCatalogData.Panels());

        var species = ExtraCatalogData.ExoticSpecies();
        db.AddRange(species);
        db.AddRange(ExtraCatalogData.ExoticProcedures(species.ToDictionary(s => s.Name, s => s.Id)));
        db.AddRange(ExtraCatalogData.ConsentTemplates());
        db.AddRange(ExtraCatalogData.MessageTemplates());
        db.AddRange(ExtraCatalogData.FeastDates());
        db.AddRange(ExtraCatalogData.CriticalAntibiotics());
        db.AddRange(new ExoticSettings(), new InseminationSettings(), new FieldSettings(), new LabSettings());
        db.SaveChanges();
    }

    private void SeedDemo(VetNexusDbContext db, Func<string, string> hashPassword, DateOnly today)
    {
        new DemoDataBuilder(db, hashPassword, passwords, today).Build();
        db.SaveChanges();
    }
}
