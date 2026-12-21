namespace VetNexus.Entities.Common;

/// <summary>Bütün varlıkların ortak alanları.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = SequentialGuid.New();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    /// <summary>İyimser eşzamanlılık damgası; veritabanı üretir.</summary>
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// Yumuşak silinen varlık. Yalnız bu arayüzü taşıyan tablolarda silinen kayıtlar sorgulardan süzülür
/// (web uygulamasında sorgu süzgeci olan tablolar).
/// </summary>
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
}
