using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class ProductConfiguration() : EntityConfiguration<Product>("Products")
{
    protected override void Map(EntityTypeBuilder<Product> b)
    {
        b.Property(e => e.Name).HasMaxLength(150);
        b.Property(e => e.ActiveIngredient).HasMaxLength(150);
        b.Property(e => e.Unit).HasMaxLength(20);
        b.Property(e => e.Manufacturer).HasMaxLength(150);
    }
}

public class PreventiveProcedureConfiguration() : EntityConfiguration<PreventiveProcedure>("PreventiveProcedures")
{
    protected override void Map(EntityTypeBuilder<PreventiveProcedure> b)
    {
        b.Property(e => e.Name).HasMaxLength(150);
        b.HasIndex(e => e.TargetKind);
    }
}

public class PreventiveApplicationConfiguration() : EntityConfiguration<PreventiveApplication>("PreventiveApplications")
{
    protected override void Map(EntityTypeBuilder<PreventiveApplication> b)
    {
        b.Property(e => e.Dose).HasMaxLength(100);
        b.Property(e => e.Note).HasMaxLength(500);
        b.HasIndex(e => new { e.AnimalId, e.ProcedureId, e.Date });
        b.HasIndex(e => e.BulkApplicationId);
    }
}

public class BulkApplicationConfiguration() : EntityConfiguration<BulkApplication>("BulkApplications")
{
    protected override void Map(EntityTypeBuilder<BulkApplication> b) => b.HasIndex(e => e.Date);
}
