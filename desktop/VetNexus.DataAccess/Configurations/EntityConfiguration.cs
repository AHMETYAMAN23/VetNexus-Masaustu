using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

/// <summary>Ortak alanların eşlemesi. Her varlığın kendi konfigürasyonu bundan türer.</summary>
public abstract class EntityConfiguration<T>(string tableName) : IEntityTypeConfiguration<T> where T : BaseEntity
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.ToTable(tableName);
        builder.HasKey(e => e.Id);
        // Kimliği uygulama üretir; EF bunu bilmezse izlenen ebeveyne eklenen yeni çocuğu "değişmiş" sayar.
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.RowVersion).IsRowVersion();
        Map(builder);
    }

    protected abstract void Map(EntityTypeBuilder<T> builder);
}
