using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class FieldPlanConfiguration() : EntityConfiguration<FieldPlan>("FieldPlans")
{
    protected override void Map(EntityTypeBuilder<FieldPlan> b)
    {
        b.HasIndex(e => new { e.VeterinarianId, e.Date });
        b.HasMany(e => e.Tasks).WithOne(e => e.FieldPlan).HasForeignKey(e => e.FieldPlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class FieldTaskConfiguration() : EntityConfiguration<FieldTask>("FieldTasks")
{
    protected override void Map(EntityTypeBuilder<FieldTask> b)
    {
        b.Property(e => e.SourceType).HasMaxLength(40);
        b.Property(e => e.Description).HasMaxLength(500);
        b.HasIndex(e => new { e.SourceType, e.SourceId, e.AnimalId });
    }
}

public class FieldSettingsConfiguration() : EntityConfiguration<FieldSettings>("FieldSettings")
{
    protected override void Map(EntityTypeBuilder<FieldSettings> b) { }
}
