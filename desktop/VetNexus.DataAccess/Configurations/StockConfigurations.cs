using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class StockItemConfiguration() : EntityConfiguration<StockItem>("StockItems")
{
    protected override void Map(EntityTypeBuilder<StockItem> b)
    {
        b.Property(e => e.Name).HasMaxLength(150);
        b.Property(e => e.ActiveIngredient).HasMaxLength(150);
        b.Property(e => e.AntibioticClass).HasMaxLength(100);
        b.Property(e => e.Gtin).HasMaxLength(14);
        b.Property(e => e.AmountPerPackage).HasPrecision(18, 4);
        b.Property(e => e.CriticalLevel).HasPrecision(18, 4);
        b.HasIndex(e => e.Gtin);
        b.HasMany(e => e.WithdrawalPeriods).WithOne(e => e.StockItem).HasForeignKey(e => e.StockItemId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Batches).WithOne(e => e.StockItem).HasForeignKey(e => e.StockItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockWithdrawalPeriodConfiguration() : EntityConfiguration<StockWithdrawalPeriod>("StockWithdrawalPeriods")
{
    protected override void Map(EntityTypeBuilder<StockWithdrawalPeriod> b) =>
        b.HasIndex(e => new { e.StockItemId, e.Kind }).IsUnique();
}

public class StockBatchConfiguration() : EntityConfiguration<StockBatch>("StockBatches")
{
    protected override void Map(EntityTypeBuilder<StockBatch> b)
    {
        b.ToTable(t => t.HasCheckConstraint("CK_StockBatches_Amount", "[Amount] >= 0"));
        b.Property(e => e.LotNo).HasMaxLength(50);
        b.Property(e => e.Supplier).HasMaxLength(150);
        b.Property(e => e.Amount).HasPrecision(18, 4);
        b.HasIndex(e => new { e.StockItemId, e.ExpiresOn });
    }
}

public class StockMovementConfiguration() : EntityConfiguration<StockMovement>("StockMovements")
{
    protected override void Map(EntityTypeBuilder<StockMovement> b)
    {
        b.Property(e => e.Amount).HasPrecision(18, 4);
        b.Property(e => e.SourceType).HasMaxLength(30);
        b.Property(e => e.Description).HasMaxLength(300);
        b.HasIndex(e => new { e.SourceType, e.SourceId });
        b.HasIndex(e => e.Date);
    }
}

public class NitrogenTankConfiguration() : EntityConfiguration<NitrogenTank>("NitrogenTanks")
{
    protected override void Map(EntityTypeBuilder<NitrogenTank> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.Location).HasMaxLength(150);
    }
}
