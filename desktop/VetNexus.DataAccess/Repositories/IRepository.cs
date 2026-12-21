namespace VetNexus.DataAccess.Repositories;

/// <summary>Bir varlık tablosuna erişim. İş kuralı içermez.</summary>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>Sorgu; yumuşak silinen varlıklarda silinmiş kayıtlar süzülür.</summary>
    IQueryable<T> Query();

    /// <summary>Silinmiş kayıtlar dahil sorgu.</summary>
    IQueryable<T> QueryAll();

    /// <summary>Kimliğe göre kayıt (silinmişler dahil); yoksa null.</summary>
    T? Find(Guid id);

    void Add(T entity);
    void AddRange(IEnumerable<T> entities);

    /// <summary>Kalıcı siler. Yumuşak silme için <see cref="BaseEntity.IsDeleted"/> kullanılır.</summary>
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}
