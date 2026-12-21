namespace VetNexus.Entities;

/// <summary>Bir veterinerin bir günlük çiftlik ziyareti planı.</summary>
public class FieldPlan : BaseEntity, ISoftDelete
{
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateOnly Date { get; set; }
    public decimal TotalKm { get; set; }
    public int TotalMinutes { get; set; }
    /// <summary>Şüpheli işletmeler ayrı turda ziyaret edilir.</summary>
    public bool SeparateSuspiciousTour { get; set; }
    public List<FieldTask> Tasks { get; set; } = [];
}

public class FieldTask : BaseEntity
{
    public Guid FieldPlanId { get; set; }
    public FieldPlan FieldPlan { get; set; } = null!;
    public Guid FarmId { get; set; }
    public Farm Farm { get; set; } = null!;
    public FieldTaskType Type { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public Guid? AnimalId { get; set; }
    public RegisteredAnimal? Animal { get; set; }
    public int Priority { get; set; }
    public int Order { get; set; }
    public int TourNo { get; set; } = 1;
    public int EstimatedMinutes { get; set; }
    public BiosecurityClass Biosecurity { get; set; }
    public FieldTaskStatus Status { get; set; }
    public string? Description { get; set; }
}

/// <summary>Saha planlama süreleri ve kapasite sınırları (tek satır).</summary>
public class FieldSettings : BaseEntity
{
    public int VaccineMinutes { get; set; } = 2;
    public int ParasiteMinutes { get; set; } = 2;
    public int ScreeningMinutes { get; set; } = 5;
    public int CareMinutes { get; set; } = 10;
    public int CheckupMinutes { get; set; } = 10;
    public int PregnancyCheckMinutes { get; set; } = 8;
    public int PoultryFlockMinutes { get; set; } = 30;
    public int CollectionMinutes { get; set; } = 10;
    public int SurveillanceMinutes { get; set; } = 20;
    public int FarmPreparationMinutes { get; set; } = 10;
    public int BiosecurityExtraMinutes { get; set; } = 20;
    public double RoadCurveFactor { get; set; } = 1.3;
    public double AverageSpeedKmh { get; set; } = 50;
    public double MaxTravelRatio { get; set; } = 0.40;
    public double ClinicLatitude { get; set; } = 38.6810;
    public double ClinicLongitude { get; set; } = 39.2264;
    public TimeOnly DayStart { get; set; } = new(8, 30);
}
