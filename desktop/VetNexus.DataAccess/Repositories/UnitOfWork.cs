namespace VetNexus.DataAccess.Repositories;

public sealed class UnitOfWork(VetNexusDbContext context) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    public IRepository<T> Repository<T>() where T : BaseEntity
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
            _repositories[typeof(T)] = repository = new Repository<T>(context);
        return (IRepository<T>)repository;
    }

    public void ExpectVersion(BaseEntity entity, byte[]? rowVersion)
    {
        if (rowVersion is { Length: > 0 })
            context.Entry(entity).Property(e => e.RowVersion).OriginalValue = rowVersion;
    }

    public void SaveChanges()
    {
        try
        {
            context.SaveChanges();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(ex);
        }
    }

    public void Dispose() => context.Dispose();
}

public sealed class UnitOfWorkFactory(IDbContextFactory<VetNexusDbContext> contextFactory) : IUnitOfWorkFactory
{
    public IUnitOfWork Create() => new UnitOfWork(contextFactory.CreateDbContext());
}

public sealed class ConcurrencyException(Exception inner)
    : Exception("Bu kayıt başka bir kullanıcı tarafından değiştirildi. Listeyi yenileyip tekrar deneyin.", inner);
