namespace VetNexus.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = "";
    public ProductType Type { get; set; }
    public string? ActiveIngredient { get; set; }
    public string Unit { get; set; } = "doz";
    public bool ForbiddenInPregnancy { get; set; }
    public string? Manufacturer { get; set; }
}

/// <summary>Koruyucu işlem tanımı: hangi türe, hangi kuralla, hangi koşulda uygulanacağı.</summary>
public class PreventiveProcedure : BaseEntity
{
    public string Name { get; set; } = "";
    public ProcedureType Type { get; set; }
    public AnimalKind TargetKind { get; set; }
    public RuleType Rule { get; set; }
    public int? IntervalDays { get; set; }
    public int? MinAgeDays { get; set; }
    public int? MaxAgeDays { get; set; }
    public Sex? SexCondition { get; set; }
    public bool? DairyCondition { get; set; }
    public ReproductionEventType? TriggerEvent { get; set; }
    public int? DayOffset { get; set; }
    public int? StartMonth { get; set; }
    public int? EndMonth { get; set; }
    public Guid? DefaultProductId { get; set; }
    public Product? DefaultProduct { get; set; }
    public AnimalGroup RequiredSpecialty { get; set; }
    public int? DoseNo { get; set; }
    public int? DaysBetweenDoses { get; set; }
    public bool? NeuteredCondition { get; set; }
    public LivingArea? LivingAreaCondition { get; set; }
    public BreedSize? SizeCondition { get; set; }
    public bool IsRegionalRisk { get; set; }
    public ExoticClass? ExoticClassCondition { get; set; }
    public Guid? ExoticSpeciesConditionId { get; set; }
    public ExoticSpecies? ExoticSpeciesCondition { get; set; }
}

public class PreventiveApplication : BaseEntity, ISoftDelete
{
    public Guid ProcedureId { get; set; }
    public PreventiveProcedure Procedure { get; set; } = null!;
    public Guid AnimalId { get; set; }
    public RegisteredAnimal Animal { get; set; } = null!;
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime Date { get; set; }
    public string Dose { get; set; } = "";
    /// <summary>İşlemin bu hayvana bilinçli olarak uygulanmayacağı kaydı; borç ve stok hareketi üretmez.</summary>
    public bool IsSkipped { get; set; }
    public string? Result { get; set; }
    public string? Note { get; set; }
    public string? LotNo { get; set; }
    public Guid? BulkApplicationId { get; set; }
    public BulkApplication? BulkApplication { get; set; }
}

/// <summary>Bir işletmede tek seferde çok sayıda hayvana uygulanan koruyucu işlem.</summary>
public class BulkApplication : BaseEntity
{
    public Guid FarmId { get; set; }
    public Farm Farm { get; set; } = null!;
    public Guid ProcedureId { get; set; }
    public PreventiveProcedure Procedure { get; set; } = null!;
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime Date { get; set; }
    public int AnimalCount { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsUndone { get; set; }
}
