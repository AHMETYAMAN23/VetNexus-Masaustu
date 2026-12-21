namespace VetNexus.DataAccess.Repositories;

/// <summary>Tek iş işleminin sınırı: aynı context üzerindeki bütün değişiklikler tek seferde kaydedilir.</summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<T> Repository<T>() where T : BaseEntity;

    /// <summary>
    /// Kaydın düzenlemeye açıldığı andaki damgasını bildirir; o zamandan beri değişmişse kayıt reddedilir.
    /// </summary>
    void ExpectVersion(BaseEntity entity, byte[]? rowVersion);

    /// <exception cref="ConcurrencyException">Kayıt başka bir kullanıcı tarafından değiştirilmişse.</exception>
    void SaveChanges();
}

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}

/// <summary>Sık kullanılan depo çağrılarının kısa yazımı.</summary>
public static class UnitOfWorkExtensions
{
    public static IQueryable<T> Query<T>(this IUnitOfWork uow) where T : BaseEntity => uow.Repository<T>().Query();
    public static IQueryable<T> QueryAll<T>(this IUnitOfWork uow) where T : BaseEntity => uow.Repository<T>().QueryAll();
    public static T? Find<T>(this IUnitOfWork uow, Guid? id) where T : BaseEntity =>
        id is { } value ? uow.Repository<T>().Find(value) : null;
    public static void Add<T>(this IUnitOfWork uow, T entity) where T : BaseEntity => uow.Repository<T>().Add(entity);
    public static void Remove<T>(this IUnitOfWork uow, T entity) where T : BaseEntity => uow.Repository<T>().Remove(entity);
}
