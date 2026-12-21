namespace VetNexus.Entities;

public class Appointment : BaseEntity, ISoftDelete
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid? AnimalId { get; set; }
    public RegisteredAnimal? Animal { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Complaint { get; set; } = "";
    public Urgency Urgency { get; set; } = Urgency.Normal;
    public bool IsFieldVisit { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? CancelReason { get; set; }
}

public class Examination : BaseEntity
{
    public Guid AnimalId { get; set; }
    public RegisteredAnimal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    public DateTime Date { get; set; }
    public string Complaint { get; set; } = "";
    public string Findings { get; set; } = "";
    public decimal? Temperature { get; set; }
    public string Diagnosis { get; set; } = "";
    public string? Notes { get; set; }
    public List<ExaminationPrescription> Prescriptions { get; set; } = [];
}

/// <summary>Muayenede reçeteye yazılan ürün (stoktan düşmez).</summary>
public class ExaminationPrescription : BaseEntity
{
    public Guid ExaminationId { get; set; }
    public Examination Examination { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Dose { get; set; } = "";
    public int Days { get; set; }
    public string Route { get; set; } = "";
}

/// <summary>Stoktan düşen ilaç tedavisi ve arınma bitişleri.</summary>
public class Treatment : BaseEntity
{
    public const int MaxDays = 60;
    public const int MaxTimesPerDay = 6;

    public Guid AnimalId { get; set; }
    public RegisteredAnimal Animal { get; set; } = null!;
    public string Diagnosis { get; set; } = "";
    public Guid StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public string? LotNo { get; set; }
    public decimal Dose { get; set; }
    public StockUnit DoseUnit { get; set; }
    public AdministrationRoute Route { get; set; }
    public int Days { get; set; }
    public int TimesPerDay { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateOnly StartsOn { get; set; }
    public DateOnly? MilkWithdrawalEnd { get; set; }
    public DateOnly? MeatWithdrawalEnd { get; set; }
    public DateOnly? EggWithdrawalEnd { get; set; }
    public string? Note { get; set; }
    /// <summary>Karekod okutularak seçilen parti; boşsa FEFO uygulanmıştır.</summary>
    public Guid? ScannedBatchId { get; set; }
    public StockBatch? ScannedBatch { get; set; }

    public DateOnly LastDay => StartsOn.AddDays(Days - 1);
    public decimal TotalAmount => Dose * TimesPerDay * Days;
}

/// <summary>Direnç izleminde "kritik" sayılan antibiyotik ya da sınıf.</summary>
public class CriticalAntibiotic : BaseEntity
{
    public string Name { get; set; } = "";
}

/// <summary>Kesim öncesi et arınmasının denetlendiği bayram günü.</summary>
public class FeastOfSacrificeDate : BaseEntity
{
    public const int MinYear = 2000;
    public const int MaxYear = 2100;

    /// <summary>Örnek ilk günler; hicri takvime bağlı olduğu için resmî takvimden doğrulanmalıdır.</summary>
    public static readonly DateOnly[] DefaultDays = [new(2025, 6, 6), new(2026, 5, 27), new(2027, 5, 16), new(2028, 5, 5), new(2029, 4, 24), new(2030, 4, 13)];

    public int Year { get; set; }
    public DateOnly FirstDay { get; set; }
}
