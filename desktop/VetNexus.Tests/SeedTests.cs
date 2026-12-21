using Microsoft.EntityFrameworkCore;
using VetNexus.DataAccess;
using VetNexus.DataAccess.Repositories;
using VetNexus.Entities;
using VetNexus.Tests.Infrastructure;

namespace VetNexus.Tests;

[Collection(DatabaseCollection.Name)]
public class SeedTests(TestDatabase database)
{
    [Fact]
    public void Seed_loads_catalog_and_demo_records()
    {
        using var uow = database.Get<IUnitOfWorkFactory>().Create();
        Assert.True(uow.Query<User>().Any(u => u.UserName == "admin" && u.Role == Role.Administrator));
        Assert.Equal(69, uow.Query<PreventiveProcedure>().Count());
        Assert.True(uow.Query<RegisteredAnimal>().Count() > 60);
        Assert.Contains("TR23-100001", uow.Query<RegisteredAnimal>().Select(a => a.Identity));
    }

    [Fact]
    public void Batch_amounts_equal_the_sum_of_their_movements()
    {
        using var uow = database.Get<IUnitOfWorkFactory>().Create();
        var movements = uow.Query<StockMovement>().GroupBy(m => m.StockBatchId).ToDictionary(g => g.Key, g => g.Sum(m => m.Amount));
        Assert.All(uow.Query<StockBatch>().ToList(), b => Assert.Equal(b.Amount, movements.GetValueOrDefault(b.Id)));
    }

    [Fact]
    public void Every_entity_class_has_a_table()
    {
        using var db = database.Get<IDbContextFactory<VetNexusDbContext>>().CreateDbContext();
        var mapped = db.Model.GetEntityTypes().Select(t => t.ClrType).ToHashSet();
        var entities = typeof(BaseEntity).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(BaseEntity)));
        Assert.Empty(entities.Where(t => !mapped.Contains(t)).Select(t => t.Name));
    }
}
