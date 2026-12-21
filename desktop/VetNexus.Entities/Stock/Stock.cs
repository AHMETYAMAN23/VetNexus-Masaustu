namespace VetNexus.Entities;

public class StockItem : BaseEntity, ISoftDelete
{
    public string Name { get; set; } = "";
    public StockType Type { get; set; }
    public StockUnit Unit { get; set; }
    public decimal AmountPerPackage { get; set; } = 1;
    public decimal CriticalLevel { get; set; }
    /// <summary>Uygun hayvan türleri; boşsa bütün türler.</summary>
    public List<AnimalKind> SuitableKinds { get; set; } = [];
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public string? ActiveIngredient { get; set; }
    public bool IsAntibiotic { get; set; }
    public string? AntibioticClass { get; set; }
    public bool ForbiddenInLactation { get; set; }
    public decimal SalePrice { get; set; }
    public string? Gtin { get; set; }
    public Guid? BullId { get; set; }
    public Bull? Bull { get; set; }
    public List<StockWithdrawalPeriod> WithdrawalPeriods { get; set; } = [];
    public List<StockBatch> Batches { get; set; } = [];

    public bool SuitsKind(AnimalKind kind) => SuitableKinds.Count == 0 || SuitableKinds.Contains(kind);
}

/// <summary>İlacın bir hayvan türündeki arınma süreleri (gün).</summary>
public class StockWithdrawalPeriod : BaseEntity
{
    public Guid StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public AnimalKind Kind { get; set; }
    public int MilkDays { get; set; }
    public int MeatDays { get; set; }
    public int EggDays { get; set; }
}

public class StockBatch : BaseEntity
{
    public Guid StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public string LotNo { get; set; } = "";
    public DateOnly ExpiresOn { get; set; }
    public decimal Amount { get; set; }
    public decimal PurchasePrice { get; set; }
    public string? Supplier { get; set; }
    public DateOnly ReceivedOn { get; set; }
    public Guid? NitrogenTankId { get; set; }
    public NitrogenTank? NitrogenTank { get; set; }
    public int? Canister { get; set; }
}

/// <summary>Stok hareketi. Silinmez; düzeltme yeni hareketle yapılır.</summary>
public class StockMovement : BaseEntity
{
    public Guid StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public Guid StockBatchId { get; set; }
    public StockBatch StockBatch { get; set; } = null!;
    public StockMovementType Type { get; set; }
    /// <summary>İşaretli miktar: giriş ve iade artı, düşümler eksi.</summary>
    public decimal Amount { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public DateTime Date { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public string? Description { get; set; }
}

/// <summary>Spermaların saklandığı azot tankı.</summary>
public class NitrogenTank : BaseEntity
{
    public string Name { get; set; } = "";
    public string? Location { get; set; }
    public DateOnly LastFilledOn { get; set; }
    public int CanisterCount { get; set; } = 6;
}
