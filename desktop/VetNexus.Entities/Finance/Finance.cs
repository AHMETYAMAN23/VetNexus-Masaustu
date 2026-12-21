namespace VetNexus.Entities;

/// <summary>Cari ya da stok hareketini doğuran işlem.</summary>
public static class SourceTypes
{
    public const string Examination = "Examination";
    public const string Preventive = "Preventive";
    public const string BulkApplication = "BulkApplication";
    public const string Surgery = "Surgery";
    public const string Hospitalization = "Hospitalization";
    public const string Treatment = "Treatment";
    public const string ProductSale = "ProductSale";
    public const string Cheque = "Cheque";
    public const string InseminationService = "InseminationService";
    public const string InseminationSemen = "InseminationSemen";
    public const string Insemination = "Insemination";
}

/// <summary>Cari hareket. Hiç silinmez; iptal, ters kayıtla (<see cref="EntryType.Reversal"/>) yapılır.</summary>
public class AccountEntry : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public DateTime Date { get; set; }
    public EntryType Type { get; set; }
    public decimal Amount { get; set; }
    public DateOnly? DueDate { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public Guid? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public Guid? ReversedEntryId { get; set; }
    public AccountEntry? ReversedEntry { get; set; }
    public string Description { get; set; } = "";
    public int? ReceiptNo { get; set; }
    public Guid? CollectedByUserId { get; set; }
    public User? CollectedByUser { get; set; }
}

/// <summary>Bir ödemenin bir borcu kapattığı tutar (FIFO).</summary>
public class PaymentAllocation : BaseEntity
{
    public Guid PaymentEntryId { get; set; }
    public AccountEntry PaymentEntry { get; set; } = null!;
    public Guid DebtEntryId { get; set; }
    public AccountEntry DebtEntry { get; set; } = null!;
    public decimal Amount { get; set; }
}

public class ChequeNote : BaseEntity
{
    public Guid PaymentEntryId { get; set; }
    public AccountEntry PaymentEntry { get; set; } = null!;
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public PaymentMethod Type { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public string BankOrDebtor { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public ChequeStatus Status { get; set; }
    public DateOnly? StatusDate { get; set; }
}

/// <summary>Klinik gideri. İptal edilen gider silinmez, <see cref="BaseEntity.IsDeleted"/> ile işaretlenir.</summary>
public class Expense : BaseEntity
{
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public string? DocumentNo { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
}

public class ServicePrice : BaseEntity
{
    public ServiceType Service { get; set; }
    public Guid? ProcedureId { get; set; }
    public PreventiveProcedure? Procedure { get; set; }
    /// <summary>Boşsa bütün hayvan grupları için geçerlidir.</summary>
    public AnimalGroup? AnimalGroup { get; set; }
    public decimal UnitPrice { get; set; }
    public DateOnly ValidFrom { get; set; }
}
