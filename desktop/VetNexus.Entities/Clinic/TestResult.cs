namespace VetNexus.Entities;

/// <summary>Tahlil sonucu. Antibiyogramda duyarlılıklar, laboratuvarda parametre değerleri eklenir.</summary>
public class TestResult : BaseEntity
{
    public Guid AnimalId { get; set; }
    public RegisteredAnimal Animal { get; set; } = null!;
    public Guid? ExaminationId { get; set; }
    public Examination? Examination { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime Date { get; set; }
    public TestType Type { get; set; }
    public string Summary { get; set; } = "";
    public bool? IsPositive { get; set; }
    public string? AttachmentPath { get; set; }

    public SampleType? SampleType { get; set; }
    public string? Pathogen { get; set; }
    public List<AntibioticSusceptibility> Susceptibilities { get; set; } = [];

    public Guid? PanelId { get; set; }
    public LabPanel? Panel { get; set; }
    public string? SampleNo { get; set; }
    public DateTime? CollectedAt { get; set; }
    public LabSource? Source { get; set; }
    public string? DeviceName { get; set; }
    public Guid? LabFileId { get; set; }
    public LabFile? LabFile { get; set; }
    public bool IsCriticalAcknowledged { get; set; }
    public List<LabValue> Values { get; set; } = [];

    public bool HasCriticalValue => Values.Any(v => v.Flag is LabFlag.CriticalLow or LabFlag.CriticalHigh);
}

public class AntibioticSusceptibility : BaseEntity
{
    public Guid TestResultId { get; set; }
    public TestResult TestResult { get; set; } = null!;
    public string Antibiotic { get; set; } = "";
    public SusceptibilityResult Result { get; set; }
}

/// <summary>Ölçülen değer; referans aralığı sonradan değişse de sonuç bozulmasın diye kopyalanır.</summary>
public class LabValue : BaseEntity
{
    public Guid TestResultId { get; set; }
    public TestResult TestResult { get; set; } = null!;
    public string Code { get; set; } = "";
    public string ParameterName { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Value { get; set; }
    public LabFlag Flag { get; set; }
    public decimal? RefLow { get; set; }
    public decimal? RefHigh { get; set; }
    public decimal? CriticalLow { get; set; }
    public decimal? CriticalHigh { get; set; }
    public int Decimals { get; set; }
    public bool IsCalculated { get; set; }
}
