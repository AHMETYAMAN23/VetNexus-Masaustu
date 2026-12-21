namespace VetNexus.DataAccess.Repositories;

public class Repository<T>(VetNexusDbContext context) : IRepository<T> where T : BaseEntity
{
    private static readonly bool IsSoftDeleted = typeof(ISoftDelete).IsAssignableFrom(typeof(T));

    public IQueryable<T> Query() => IsSoftDeleted ? context.Set<T>().Where(e => !e.IsDeleted) : context.Set<T>();
    public IQueryable<T> QueryAll() => context.Set<T>();
    public T? Find(Guid id) => context.Set<T>().Find(id);
    public void Add(T entity) => context.Set<T>().Add(entity);
    public void AddRange(IEnumerable<T> entities) => context.Set<T>().AddRange(entities);
    public void Remove(T entity) => context.Set<T>().Remove(entity);
    public void RemoveRange(IEnumerable<T> entities) => context.Set<T>().RemoveRange(entities);
}
