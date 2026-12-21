namespace VetNexus.Entities;

public class LabPanel : BaseEntity
{
    public string Name { get; set; } = "";
    public PanelType Type { get; set; }
    public int SortOrder { get; set; }
    public List<LabParameter> Parameters { get; set; } = [];
}

public class LabParameter : BaseEntity
{
    public Guid PanelId { get; set; }
    public LabPanel Panel { get; set; } = null!;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Decimals { get; set; }
    /// <summary>Cihaz çıktısında geçebilecek diğer adlar, noktalı virgülle ayrılır.</summary>
    public string? Synonyms { get; set; }
    public int SortOrder { get; set; }
    public List<LabReferenceRange> ReferenceRanges { get; set; } = [];
}

public class LabReferenceRange : BaseEntity
{
    public Guid ParameterId { get; set; }
    public LabParameter Parameter { get; set; } = null!;
    public AnimalKind Kind { get; set; }
    public LabAgeGroup? AgeGroup { get; set; }
    public decimal Low { get; set; }
    public decimal High { get; set; }
    public decimal? CriticalLow { get; set; }
    public decimal? CriticalHigh { get; set; }
    public string? Source { get; set; }
}

/// <summary>Laboratuvar uyarı eşikleri (tek satır).</summary>
public class LabSettings : BaseEntity
{
    /// <summary>Bu değerin üstündeki BHB subklinik ketozis uyarısı verir (mmol/L).</summary>
    public decimal BhbThreshold { get; set; } = 1.2m;
    /// <summary>Bu değerin altındaki kalsiyum hipokalsemi uyarısı verir (mmol/L).</summary>
    public decimal CalciumLowThreshold { get; set; } = 2.0m;
    public decimal AnionGapTolerance { get; set; } = 2m;
}

public class Sample : BaseEntity
{
    public string SampleNo { get; set; } = "";
    public Guid AnimalId { get; set; }
    public RegisteredAnimal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public SampleType Type { get; set; }
    public DateTime CollectedAt { get; set; }
    public Guid? PanelId { get; set; }
    public LabPanel? Panel { get; set; }
}

/// <summary>Aktarılan cihaz dosyası. Aynı içerik ikinci kez aktarılmaz.</summary>
public class LabFile : BaseEntity
{
    public string Name { get; set; } = "";
    public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = [];
    public string ContentHash { get; set; } = "";
    public DateTime UploadedAt { get; set; }
}

/// <summary>Cihazın CSV çıktısındaki sütunların anlamı.</summary>
public class DeviceProfile : BaseEntity
{
    public string Name { get; set; } = "";
    public string? DeviceName { get; set; }
    public string Separator { get; set; } = ";";
    public bool UsesDecimalComma { get; set; } = true;
    public string? SampleNoColumn { get; set; }
    public string? PatientColumn { get; set; }
    public string? DateColumn { get; set; }
    public List<DeviceColumnMapping> Mappings { get; set; } = [];
}

public class DeviceColumnMapping : BaseEntity
{
    public Guid ProfileId { get; set; }
    public DeviceProfile Profile { get; set; } = null!;
    public string Column { get; set; } = "";
    public string ParameterCode { get; set; } = "";
}

/// <summary>Dosyadan okunmuş, doğrulama bekleyen sonuç.</summary>
public class IncomingResult : BaseEntity
{
    public Guid LabFileId { get; set; }
    public LabFile LabFile { get; set; } = null!;
    public string FileName { get; set; } = "";
    public int RowNo { get; set; } = 1;
    public DateTime ReceivedAt { get; set; }
    public string ParsedJson { get; set; } = "{}";
    public string? DeviceProfileName { get; set; }
    public Guid? SuggestedAnimalId { get; set; }
    public RegisteredAnimal? SuggestedAnimal { get; set; }
    public MatchConfidence MatchConfidence { get; set; }
    public string? MatchReason { get; set; }
    public IncomingResultStatus Status { get; set; }
    public Guid? TestResultId { get; set; }
    public TestResult? TestResult { get; set; }
}

/// <summary>Cihazın CSV bıraktığı klasör.</summary>
public class WatchedFolder : BaseEntity
{
    public string Path { get; set; } = "";
    public Guid? DeviceProfileId { get; set; }
    public DeviceProfile? DeviceProfile { get; set; }
}
