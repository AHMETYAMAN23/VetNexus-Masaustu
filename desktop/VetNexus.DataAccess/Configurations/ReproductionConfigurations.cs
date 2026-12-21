using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class ReproductionRecordConfiguration() : EntityConfiguration<ReproductionRecord>("ReproductionRecords")
{
    protected override void Map(EntityTypeBuilder<ReproductionRecord> b)
    {
        b.Property(e => e.Note).HasMaxLength(500);
        b.HasIndex(e => new { e.AnimalId, e.Date });
        b.HasOne(e => e.RelatedInsemination).WithMany().HasForeignKey(e => e.RelatedInseminationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReproductionParameterConfiguration() : EntityConfiguration<ReproductionParameter>("ReproductionParameters")
{
    protected override void Map(EntityTypeBuilder<ReproductionParameter> b) => b.HasIndex(e => e.Kind).IsUnique();
}

public class BullConfiguration() : EntityConfiguration<Bull>("Bulls")
{
    protected override void Map(EntityTypeBuilder<Bull> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.BreedName).HasMaxLength(100);
        b.Property(e => e.RegistryNo).HasMaxLength(50);
        b.Property(e => e.ProductionCentre).HasMaxLength(150);
        b.Property(e => e.Note).HasMaxLength(500);
        b.HasIndex(e => e.RegistryNo);
    }
}

public class InseminatorConfiguration() : EntityConfiguration<Inseminator>("Inseminators")
{
    protected override void Map(EntityTypeBuilder<Inseminator> b)
    {
        b.Property(e => e.FullName).HasMaxLength(100);
        b.Property(e => e.CertificateNo).HasMaxLength(50);
        b.Property(e => e.Phone).HasMaxLength(20);
    }
}

public class InseminationSettingsConfiguration() : EntityConfiguration<InseminationSettings>("InseminationSettings")
{
    protected override void Map(EntityTypeBuilder<InseminationSettings> b) { }
}

public class SyncProtocolConfiguration() : EntityConfiguration<SyncProtocol>("SyncProtocols")
{
    protected override void Map(EntityTypeBuilder<SyncProtocol> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.Description).HasMaxLength(500);
        b.HasMany(e => e.Steps).WithOne(e => e.Protocol).HasForeignKey(e => e.ProtocolId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SyncProtocolStepConfiguration() : EntityConfiguration<SyncProtocolStep>("SyncProtocolSteps")
{
    protected override void Map(EntityTypeBuilder<SyncProtocolStep> b)
    {
        b.Property(e => e.Description).HasMaxLength(150);
        b.Property(e => e.Dose).HasPrecision(18, 4);
    }
}

public class SyncProtocolRunConfiguration() : EntityConfiguration<SyncProtocolRun>("SyncProtocolRuns")
{
    protected override void Map(EntityTypeBuilder<SyncProtocolRun> b)
    {
        b.Property(e => e.ProtocolName).HasMaxLength(100);
        b.HasMany(e => e.Tasks).WithOne(e => e.Run).HasForeignKey(e => e.RunId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SyncProtocolTaskConfiguration() : EntityConfiguration<SyncProtocolTask>("SyncProtocolTasks")
{
    protected override void Map(EntityTypeBuilder<SyncProtocolTask> b)
    {
        b.Property(e => e.Description).HasMaxLength(150);
        b.Property(e => e.Dose).HasPrecision(18, 4);
        b.HasIndex(e => e.Date);
    }
}
