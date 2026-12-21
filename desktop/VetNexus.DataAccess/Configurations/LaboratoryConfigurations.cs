using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class LabPanelConfiguration() : EntityConfiguration<LabPanel>("LabPanels")
{
    protected override void Map(EntityTypeBuilder<LabPanel> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.HasMany(e => e.Parameters).WithOne(e => e.Panel).HasForeignKey(e => e.PanelId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class LabParameterConfiguration() : EntityConfiguration<LabParameter>("LabParameters")
{
    protected override void Map(EntityTypeBuilder<LabParameter> b)
    {
        b.Property(e => e.Code).HasMaxLength(20);
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.Unit).HasMaxLength(30);
        b.Property(e => e.Synonyms).HasMaxLength(300);
        b.HasIndex(e => new { e.PanelId, e.Code }).IsUnique();
        b.HasMany(e => e.ReferenceRanges).WithOne(e => e.Parameter).HasForeignKey(e => e.ParameterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class LabReferenceRangeConfiguration() : EntityConfiguration<LabReferenceRange>("LabReferenceRanges")
{
    protected override void Map(EntityTypeBuilder<LabReferenceRange> b)
    {
        b.Property(e => e.Low).HasPrecision(18, 4);
        b.Property(e => e.High).HasPrecision(18, 4);
        b.Property(e => e.CriticalLow).HasPrecision(18, 4);
        b.Property(e => e.CriticalHigh).HasPrecision(18, 4);
    }
}

public class LabSettingsConfiguration() : EntityConfiguration<LabSettings>("LabSettings")
{
    protected override void Map(EntityTypeBuilder<LabSettings> b) { }
}

public class SampleConfiguration() : EntityConfiguration<Sample>("Samples")
{
    protected override void Map(EntityTypeBuilder<Sample> b)
    {
        b.Property(e => e.SampleNo).HasMaxLength(30);
        b.HasIndex(e => e.SampleNo).IsUnique();
    }
}

public class LabFileConfiguration() : EntityConfiguration<LabFile>("LabFiles")
{
    protected override void Map(EntityTypeBuilder<LabFile> b)
    {
        b.Property(e => e.Name).HasMaxLength(260);
        b.Property(e => e.ContentType).HasMaxLength(100);
        b.Property(e => e.ContentHash).HasMaxLength(64);
        b.HasIndex(e => e.ContentHash).IsUnique();
    }
}

public class DeviceProfileConfiguration() : EntityConfiguration<DeviceProfile>("DeviceProfiles")
{
    protected override void Map(EntityTypeBuilder<DeviceProfile> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.DeviceName).HasMaxLength(100);
        b.Property(e => e.Separator).HasMaxLength(1);
        b.HasMany(e => e.Mappings).WithOne(e => e.Profile).HasForeignKey(e => e.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DeviceColumnMappingConfiguration() : EntityConfiguration<DeviceColumnMapping>("DeviceColumnMappings")
{
    protected override void Map(EntityTypeBuilder<DeviceColumnMapping> b) =>
        b.Property(e => e.ParameterCode).HasMaxLength(20);
}

public class IncomingResultConfiguration() : EntityConfiguration<IncomingResult>("IncomingResults")
{
    protected override void Map(EntityTypeBuilder<IncomingResult> b)
    {
        b.Property(e => e.FileName).HasMaxLength(260);
        b.Property(e => e.ParsedJson).HasMaxLength(-1);
        b.HasIndex(e => new { e.Status, e.ReceivedAt });
    }
}

public class WatchedFolderConfiguration() : EntityConfiguration<WatchedFolder>("WatchedFolders")
{
    protected override void Map(EntityTypeBuilder<WatchedFolder> b)
    {
        b.Property(e => e.Path).HasMaxLength(260);
        b.HasIndex(e => e.Path).IsUnique();
    }
}
