namespace VetNexus.Entities;

/// <summary>Egzotik tür tanımı: mevzuat kapsamı ve izlenecek bakım konuları.</summary>
public class ExoticSpecies : BaseEntity, ISoftDelete
{
    public string Name { get; set; } = "";
    public ExoticClass Class { get; set; }
    public bool IsCitesListed { get; set; }
    public bool RequiresPetvet { get; set; }
    public ExoticTracking Tracking { get; set; }
    public bool CanBeFoodAnimal { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Egzotik takip eşikleri (tek satır).</summary>
public class ExoticSettings : BaseEntity
{
    public int UvbChangeIntervalDays { get; set; } = 180;
    public decimal WeightLossThresholdPercent { get; set; } = 10m;
    public decimal SmallVolumeThresholdMl { get; set; } = 0.1m;
}

public class CareCondition : BaseEntity
{
    public Guid AnimalId { get; set; }
    public ExoticAnimal Animal { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string? EnclosureSize { get; set; }
    public decimal? HotZoneCelsius { get; set; }
    public decimal? CoolZoneCelsius { get; set; }
    public int? HumidityPercent { get; set; }
    public bool HasUvbLamp { get; set; }
    public DateOnly? UvbChangedOn { get; set; }
    public string? Diet { get; set; }
    public string? Substrate { get; set; }
}

public class MoltRecord : BaseEntity
{
    public Guid AnimalId { get; set; }
    public ExoticAnimal Animal { get; set; } = null!;
    public DateOnly Date { get; set; }
    public MoltResult Result { get; set; }
    public string? Note { get; set; }
}

/// <summary>Veterinerin egzotik hayvan için yazdığı değerlendirme.</summary>
public class ExoticAssessment : BaseEntity
{
    public Guid AnimalId { get; set; }
    public ExoticAnimal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string SuitableSubstances { get; set; } = "";
    public string? UnsuitableSubstances { get; set; }
    public string? FeatherCondition { get; set; }
    public string? BeakCondition { get; set; }
    public string? NailCondition { get; set; }
    public string? DentalCondition { get; set; }
    public string? Note { get; set; }
}
