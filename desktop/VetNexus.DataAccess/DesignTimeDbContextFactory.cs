using Microsoft.EntityFrameworkCore.Design;

namespace VetNexus.DataAccess;

/// <summary>
/// <c>dotnet ef</c> komutları uygulamayı başlatmadan context üretebilsin diye vardır. Migration üretmek bağlantı istemez;
/// <c>database update</c> için bağlantı dizesi <c>VETNEXUS_CONNECTION</c> ortam değişkeninden okunur.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<VetNexusDbContext>
{
    public VetNexusDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<VetNexusDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("VETNEXUS_CONNECTION"))
            .Options);
}
