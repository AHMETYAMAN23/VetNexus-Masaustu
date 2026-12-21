namespace VetNexus.Entities;

public class Surgery : BaseEntity
{
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime Date { get; set; }
    public SurgeryType Type { get; set; }
    public string AnaesthesiaMethod { get; set; } = "";
    public int AsaClass { get; set; } = 1;
    public int DurationMinutes { get; set; }
    public string? Complications { get; set; }
    public string? DischargeNote { get; set; }
    public SurgeryStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    /// <summary>Acil durumda onam alınmadan başlatıldı; onam sonradan tamamlanacak.</summary>
    public bool IsEmergencyWithoutConsent { get; set; }
    public string? EmergencyReason { get; set; }
    public Guid? StartedByVeterinarianId { get; set; }
    public Veterinarian? StartedByVeterinarian { get; set; }
}

public class Hospitalization : BaseEntity
{
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime AdmittedAt { get; set; }
    public DateTime? DischargedAt { get; set; }
    public string CageNo { get; set; } = "";
    public List<HospitalizationNote> Notes { get; set; } = [];
}

public class HospitalizationNote : BaseEntity
{
    public Guid HospitalizationId { get; set; }
    public Hospitalization Hospitalization { get; set; } = null!;
    public DateTime Date { get; set; }
    public string Note { get; set; } = "";
    public decimal? Temperature { get; set; }
    public string? GivenMedicines { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
}

public class ConsentTemplate : BaseEntity
{
    public const int MaxTextLength = 2000;
    public ConsentType Type { get; set; }
    public SurgeryType? SurgeryType { get; set; }
    public string RiskText { get; set; } = "";
}

/// <summary>Hayvan sahibinin imzaladığı onam. Risk metni imza anındaki haliyle saklanır.</summary>
public class ConsentForm : BaseEntity
{
    public const int MaxSignatureBytes = 512 * 1024;

    public ConsentType Type { get; set; }
    public Guid? SurgeryId { get; set; }
    public Surgery? Surgery { get; set; }
    public Guid? HospitalizationId { get; set; }
    public Hospitalization? Hospitalization { get; set; }
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public string ProcedureName { get; set; } = "";
    public string RiskText { get; set; } = "";
    public decimal EstimatedFeeMin { get; set; }
    public decimal EstimatedFeeMax { get; set; }
    public bool RequiresAnaesthesia { get; set; }
    public bool AnaesthesiaApproved { get; set; }
    public string SignedBy { get; set; } = "";
    public byte[] SignaturePng { get; set; } = [];
    public DateTime SignedAt { get; set; }
}

public class DischargeInstruction : BaseEntity
{
    public const int MaxTextLength = 6000;

    public Guid HospitalizationId { get; set; }
    public Hospitalization Hospitalization { get; set; } = null!;
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Text { get; set; } = "";
    public DateOnly? CheckupDate { get; set; }
    public DischargeInstructionStatus Status { get; set; }
    public Guid? ApprovedByVeterinarianId { get; set; }
    public Veterinarian? ApprovedByVeterinarian { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
