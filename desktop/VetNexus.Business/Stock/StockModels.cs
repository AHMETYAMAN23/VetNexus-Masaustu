using System.ComponentModel;
using VetNexus.Business.Animals;

namespace VetNexus.Business.Stock;

/// <summary>Depo durumu; önem sırasına göre artar.</summary>
public enum StockStatus
{
    [Description("Normal")] Normal,
    [Description("SKT yaklaşıyor")] ExpiringSoon,
    [Description("Kritik")] Critical,
    [Description("Tükendi")] OutOfStock
}

public sealed record StockItemRow(
    Guid Id, string Name, StockType Type, StockUnit Unit, decimal Available, decimal CriticalLevel, DateOnly? NearestExpiry, StockStatus Status,
    decimal SalePrice, decimal ExpiredAmount, bool IsAntibiotic)
{
    public string AvailableText => Available.ToAmount(Unit);
    public string CriticalText => CriticalLevel.ToAmount();
    public string ExpiredText => ExpiredAmount > 0 ? ExpiredAmount.ToAmount(Unit) : "";
    public string TypeText => IsAntibiotic ? $"{Type.Text()} · antibiyotik" : Type.Text();
}

public sealed record StockBatchRow(
    Guid Id, string LotNo, DateOnly ExpiresOn, int DaysLeft, decimal Amount, decimal PurchasePrice, string? Supplier, DateOnly ReceivedOn, string? Tank)
{
    public bool IsExpired => DaysLeft < 0;
    public string Remaining => IsExpired ? $"{-DaysLeft} gün geçti" : $"{DaysLeft} gün";
    public string AmountText => Amount.ToAmount();
}

/// <param name="Info">Kalemin kart bilgileri.</param>
/// <param name="Batches">Dolu partiler, kullanılacakları sırayla.</param>
public sealed record StockItemDetails(IReadOnlyList<DetailLine> Info, IReadOnlyList<StockBatchRow> Batches);

public sealed record WithdrawalForm(AnimalKind Kind, int MilkDays, int MeatDays, int EggDays);

public sealed record StockItemForm
{
    public Guid? Id { get; init; }
    public string Name { get; init; } = "";
    public StockType Type { get; init; }
    public StockUnit Unit { get; init; }
    public decimal AmountPerPackage { get; init; } = 1;
    public decimal CriticalLevel { get; init; }
    public decimal SalePrice { get; init; }

    /// <summary>Aşı ve koruyucu işlemlerin düşeceği ürün.</summary>
    public Guid? ProductId { get; init; }

    /// <summary>Boşsa bütün türler.</summary>
    public IReadOnlyList<AnimalKind> SuitableKinds { get; init; } = [];

    // Yalnız ilaçta kullanılır.
    public string? ActiveIngredient { get; init; }
    public bool IsAntibiotic { get; init; }
    public string? AntibioticClass { get; init; }
    public bool ForbiddenInLactation { get; init; }
    public IReadOnlyList<WithdrawalForm> WithdrawalPeriods { get; init; } = [];

    public byte[]? RowVersion { get; init; }
}

/// <summary>Stok girişi. <see cref="Packages"/> doluysa miktar, kutu adedi × kutu başına miktardır.</summary>
public sealed record ReceiveForm
{
    public Guid? StockItemId { get; init; }
    public string LotNo { get; init; } = "";
    public DateOnly? ExpiresOn { get; init; }
    public int? Packages { get; init; }
    public decimal? Amount { get; init; }
    public decimal PurchasePrice { get; init; }
    public string? Supplier { get; init; }

    /// <summary>Karekoddan okunan ürün numarası; kalemde yoksa ilk girişte bağlanır.</summary>
    public string? Gtin { get; init; }

    // Yalnız spermada kullanılır.
    public Guid? NitrogenTankId { get; init; }
    public int? Canister { get; init; }
}

/// <param name="BlockingError">Doluysa kutu stoğa girilemez.</param>
public sealed record BarcodeMatch(Gs1Barcode Barcode, Guid? StockItemId, string? ItemName, string? BlockingError, IReadOnlyList<string> Warnings);

public sealed record ReceivableItem(Guid Id, string Name, StockType Type, StockUnit Unit, decimal AmountPerPackage);

public sealed record MovementFilter(DateOnly From, DateOnly To, Guid? StockItemId = null, StockMovementType? Type = null);

public sealed record StockMovementRow(
    Guid Id, DateTime Date, string Item, string LotNo, StockMovementType Type, decimal Amount, StockUnit Unit, string? Source, string? Description, string? User)
{
    public string AmountText => (Amount > 0 ? "+" : "") + Amount.ToAmount(Unit);
}
