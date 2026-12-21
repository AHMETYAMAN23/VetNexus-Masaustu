namespace VetNexus.Entities;

public class ReproductionRecord : BaseEntity
{
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public ReproductionEventType Event { get; set; }
    public DateOnly Date { get; set; }
    public string? SemenInfo { get; set; }
    public PregnancyResult? Result { get; set; }
    public BirthEase? BirthEase { get; set; }
    public int? OffspringCount { get; set; }
    public Guid? RelatedInseminationId { get; set; }
    public ReproductionRecord? RelatedInsemination { get; set; }
    /// <summary>Kuruya ayırmada kullanılan kuru dönem ilacının tedavi kaydı.</summary>
    public Guid? TreatmentId { get; set; }
    public Treatment? Treatment { get; set; }
    public InseminationMethod? Method { get; set; }
    public Guid? BullId { get; set; }
    public Bull? Bull { get; set; }
    public Guid? StockBatchId { get; set; }
    public StockBatch? StockBatch { get; set; }
    public Guid? InseminatorId { get; set; }
    public Inseminator? Inseminator { get; set; }
    public DateTime? EstrusAt { get; set; }
    public EstrusDetectionMethod? EstrusDetection { get; set; }
    public DateTime? InseminatedAt { get; set; }
    /// <summary>Son doğumdan bu yana kaçıncı tohumlama olduğu.</summary>
    public int? InseminationOrder { get; set; }
    public Guid? ProtocolRunId { get; set; }
    public SyncProtocolRun? ProtocolRun { get; set; }
    public string? Note { get; set; }
}

/// <summary>Türe göre üreme süreleri.</summary>
public class ReproductionParameter : BaseEntity
{
    public AnimalKind Kind { get; set; }
    public int EstrusCycleDays { get; set; }
    public int GestationDays { get; set; }
    public int CheckMinDays { get; set; }
    public int CheckMaxDays { get; set; }
    public int DryOffDays { get; set; }
    public int PostpartumWaitDays { get; set; }
}

public class Bull : BaseEntity
{
    public string Name { get; set; } = "";
    public AnimalKind Kind { get; set; } = AnimalKind.Cattle;
    public string? BreedName { get; set; }
    public string RegistryNo { get; set; } = "";
    public string? ProductionCentre { get; set; }
    public string? Note { get; set; }
}

public class Inseminator : BaseEntity
{
    public string FullName { get; set; } = "";
    public string? CertificateNo { get; set; }
    public string? Phone { get; set; }
}

/// <summary>Tohumlama süreleri (tek satır).</summary>
public class InseminationSettings : BaseEntity
{
    public int WindowMinHours { get; set; } = 4;
    public int WindowMaxHours { get; set; } = 24;
    public int EstrusRecheckDay { get; set; } = 21;
    public int CheckMinDay { get; set; } = 30;
    public int CheckMaxDay { get; set; } = 35;
    public int NitrogenRefillIntervalDays { get; set; } = 90;
    public int NitrogenWarningDays { get; set; } = 14;
}

/// <summary>Kızgınlık senkronizasyon protokolü (ör. Ovsynch).</summary>
public class SyncProtocol : BaseEntity
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<SyncProtocolStep> Steps { get; set; } = [];
}

public class SyncProtocolStep : BaseEntity
{
    public Guid ProtocolId { get; set; }
    public SyncProtocol Protocol { get; set; } = null!;
    public int Order { get; set; }
    public int Day { get; set; }
    public string Description { get; set; } = "";
    public Guid? StockItemId { get; set; }
    public StockItem? StockItem { get; set; }
    public decimal Dose { get; set; }
    public AdministrationRoute Route { get; set; } = AdministrationRoute.IM;
    public bool IsInsemination { get; set; }
}

/// <summary>Bir hayvanda başlatılan protokol.</summary>
public class SyncProtocolRun : BaseEntity
{
    public Guid ProtocolId { get; set; }
    public SyncProtocol Protocol { get; set; } = null!;
    public string ProtocolName { get; set; } = "";
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateOnly StartsOn { get; set; }
    public List<SyncProtocolTask> Tasks { get; set; } = [];
}

public class SyncProtocolTask : BaseEntity
{
    public Guid RunId { get; set; }
    public SyncProtocolRun Run { get; set; } = null!;
    public int Order { get; set; }
    public int Day { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public Guid? StockItemId { get; set; }
    public StockItem? StockItem { get; set; }
    public decimal Dose { get; set; }
    public AdministrationRoute Route { get; set; }
    public bool IsInsemination { get; set; }
    public bool IsCompleted { get; set; }
    public DateOnly? CompletedOn { get; set; }
    public Guid? TreatmentId { get; set; }
    public Treatment? Treatment { get; set; }
    public Guid? ReproductionRecordId { get; set; }
    public ReproductionRecord? ReproductionRecord { get; set; }
}
