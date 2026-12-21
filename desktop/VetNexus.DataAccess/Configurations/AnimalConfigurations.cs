using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VetNexus.DataAccess.Configurations;

public class RegisteredAnimalConfiguration() : EntityConfiguration<RegisteredAnimal>("Animals")
{
    protected override void Map(EntityTypeBuilder<RegisteredAnimal> b)
    {
        b.HasDiscriminator<string>("AnimalType")
            .HasValue<Cattle>("Cattle").HasValue<SmallRuminant>("SmallRuminant").HasValue<Horse>("Horse")
            .HasValue<Pet>("Pet").HasValue<ExoticAnimal>("Exotic").HasValue<PoultryFlock>("Poultry");
        b.Property<string>("AnimalType").HasMaxLength(20);
        b.Property(e => e.Identity).HasMaxLength(120).UsePropertyAccessMode(PropertyAccessMode.Property);
        b.HasOne(e => e.Farm).WithMany(e => e.Animals).HasForeignKey(e => e.FarmId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(e => new { e.Kind, e.IsDeleted });
        b.HasIndex(e => e.Identity);
    }
}

public class AnimalConfiguration : IEntityTypeConfiguration<Animal>
{
    public void Configure(EntityTypeBuilder<Animal> b)
    {
        b.Property(e => e.EarTag).HasMaxLength(30);
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.MicrochipNo).HasMaxLength(15);
        b.Property(e => e.PassportNo).HasMaxLength(50);
        b.Property(e => e.Color).HasMaxLength(100);
        b.Property(e => e.MotherEarTag).HasMaxLength(30);
        b.Property(e => e.DeathCause).HasMaxLength(300);
        b.HasOne(e => e.TransferFarm).WithMany().HasForeignKey(e => e.TransferFarmId).OnDelete(DeleteBehavior.Restrict);
        // Nakilde hedef işletmede aynı küpeyle yeni kayıt açılır; bu yüzden benzersizlik serviste denetlenir.
        b.HasIndex(e => e.EarTag);
        b.HasIndex(e => e.MicrochipNo);
    }
}

public class CattleConfiguration : IEntityTypeConfiguration<Cattle>
{
    public void Configure(EntityTypeBuilder<Cattle> b) => b.Property(e => e.Use).HasColumnName("CattleUse");
}

public class HorseConfiguration : IEntityTypeConfiguration<Horse>
{
    public void Configure(EntityTypeBuilder<Horse> b) => b.Property(e => e.Use).HasColumnName("HorseUse");
}

public class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> b)
    {
        b.Property(e => e.OfficialRegistryNo).HasMaxLength(50);
        b.Property(e => e.Allergies).HasMaxLength(300);
        b.Property(e => e.ChronicDiseases).HasMaxLength(300);
        b.Property(e => e.BehaviourNote).HasMaxLength(300);
        b.Property(e => e.Diet).HasMaxLength(300);
        b.Property(e => e.PhotoPath).HasMaxLength(260);
        b.Property(e => e.IsPetvetRegistered).HasColumnName("IsPetvetRegistered");
        b.Property(e => e.PetvetRegisteredOn).HasColumnName("PetvetRegisteredOn");
    }
}

public class ExoticAnimalConfiguration : IEntityTypeConfiguration<ExoticAnimal>
{
    public void Configure(EntityTypeBuilder<ExoticAnimal> b)
    {
        b.Property(e => e.RingNo).HasMaxLength(30);
        b.Property(e => e.CitesDocumentNo).HasMaxLength(50);
        b.Property(e => e.IsPetvetRegistered).HasColumnName("IsPetvetRegistered");
        b.Property(e => e.PetvetRegisteredOn).HasColumnName("PetvetRegisteredOn");
    }
}

public class PoultryFlockConfiguration : IEntityTypeConfiguration<PoultryFlock>
{
    public void Configure(EntityTypeBuilder<PoultryFlock> b)
    {
        b.Property(e => e.BatchNo).HasMaxLength(50);
        b.Property(e => e.House).HasMaxLength(50);
        b.Ignore(e => e.MortalityPercent);
    }
}

public class BreedConfiguration() : EntityConfiguration<Breed>("Breeds")
{
    protected override void Map(EntityTypeBuilder<Breed> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.CautionNote).HasMaxLength(500);
        b.HasIndex(e => new { e.Kind, e.Name }).IsUnique();
    }
}

public class WeightMeasurementConfiguration() : EntityConfiguration<WeightMeasurement>("WeightMeasurements")
{
    protected override void Map(EntityTypeBuilder<WeightMeasurement> b)
    {
        b.Property(e => e.Kilograms).HasPrecision(10, 4);
        b.HasIndex(e => new { e.AnimalId, e.Date });
    }
}

public class PoultryDeathConfiguration() : EntityConfiguration<PoultryDeath>("PoultryDeaths")
{
    protected override void Map(EntityTypeBuilder<PoultryDeath> b) => b.HasIndex(e => new { e.FlockId, e.Date });
}

public class MilkMeasurementConfiguration() : EntityConfiguration<MilkMeasurement>("MilkMeasurements")
{
    protected override void Map(EntityTypeBuilder<MilkMeasurement> b)
    {
        b.Property(e => e.Litres).HasPrecision(5, 1);
        b.HasIndex(e => new { e.AnimalId, e.Date });
    }
}

public class ExoticSpeciesConfiguration() : EntityConfiguration<ExoticSpecies>("ExoticSpecies")
{
    protected override void Map(EntityTypeBuilder<ExoticSpecies> b)
    {
        b.Property(e => e.Name).HasMaxLength(100);
        b.HasIndex(e => e.Name).IsUnique();
    }
}

public class ExoticSettingsConfiguration() : EntityConfiguration<ExoticSettings>("ExoticSettings")
{
    protected override void Map(EntityTypeBuilder<ExoticSettings> b) =>
        b.Property(e => e.SmallVolumeThresholdMl).HasPrecision(6, 3);
}

public class CareConditionConfiguration() : EntityConfiguration<CareCondition>("CareConditions")
{
    protected override void Map(EntityTypeBuilder<CareCondition> b)
    {
        b.Property(e => e.EnclosureSize).HasMaxLength(100);
        b.Property(e => e.Diet).HasMaxLength(300);
        b.Property(e => e.Substrate).HasMaxLength(100);
        b.HasIndex(e => new { e.AnimalId, e.Date });
    }
}

public class MoltRecordConfiguration() : EntityConfiguration<MoltRecord>("MoltRecords")
{
    protected override void Map(EntityTypeBuilder<MoltRecord> b) => b.Property(e => e.Note).HasMaxLength(300);
}

public class ExoticAssessmentConfiguration() : EntityConfiguration<ExoticAssessment>("ExoticAssessments")
{
    protected override void Map(EntityTypeBuilder<ExoticAssessment> b)
    {
        b.Property(e => e.SuitableSubstances).HasMaxLength(1000);
        b.Property(e => e.UnsuitableSubstances).HasMaxLength(1000);
        b.Property(e => e.Note).HasMaxLength(500);
    }
}
