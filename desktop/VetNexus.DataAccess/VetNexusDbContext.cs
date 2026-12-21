using Microsoft.EntityFrameworkCore.Metadata;

namespace VetNexus.DataAccess;

public class VetNexusDbContext(DbContextOptions<VetNexusDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<string>().HaveMaxLength(200);
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(VetNexusDbContext).Assembly);

        foreach (var entity in builder.Model.GetEntityTypes())
        {
            // Yabancı anahtarlar varsayılan olarak silmeyi engeller; birlikte silinen alt kayıtlar
            // konfigürasyonda açıkça Cascade yapılır.
            foreach (var key in entity.GetForeignKeys())
            {
                if (((IConventionForeignKey)key).GetDeleteBehaviorConfigurationSource() != ConfigurationSource.Explicit)
                    key.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var now = DateTime.Now;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CreatedAt == default) entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
}
