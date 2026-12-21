namespace VetNexus.Business.Clinic;

public sealed record TreatmentForm
{
    public Guid? AnimalId { get; init; }
    public string? Diagnosis { get; init; }
    public Guid? StockItemId { get; init; }

    /// <summary>Uygulanan kutudan okunan karekod; okunduysa stok önce o partiden düşer.</summary>
    public string? Barcode { get; init; }

    /// <summary>Bir uygulamadaki miktar; kanatlıda partinin tamamı için.</summary>
    public decimal Dose { get; init; }
    public AdministrationRoute Route { get; init; }
    public int Days { get; init; } = 1;
    public int TimesPerDay { get; init; } = 1;
    public Guid? VeterinarianId { get; init; }
    public DateOnly StartsOn { get; init; }
    public string? Note { get; init; }
}

/// <summary>Kaydetmeden önce gösterilen hesap.</summary>
/// <param name="Errors">Kaydı engelleyen kurallar.</param>
/// <param name="Warnings">Engellemeyen uyarılar.</param>
/// <param name="LastDay">Son uygulama günü.</param>
/// <param name="Withdrawal">Bu tedaviden doğacak arınma.</param>
/// <param name="TotalAmount">Stoktan düşülecek toplam miktar.</param>
/// <param name="Unit">Miktarın birimi.</param>
/// <param name="Charge">Hesaba yazılacak borç; fiyatı olmayan ilaçta 0.</param>
/// <param name="Lots">Düşülecek partiler.</param>
public sealed record TreatmentPreview(
    IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, DateOnly LastDay, Withdrawal Withdrawal, decimal TotalAmount, StockUnit Unit,
    decimal Charge, IReadOnlyList<string> Lots);

public sealed record MedicineOption(Guid Id, string Name, StockUnit Unit, decimal Available, bool ForbiddenInLactation)
{
    public string Text => $"{Name} ({Available.ToAmount(Unit)}){(ForbiddenInLactation ? ", süt verende kullanılmaz" : "")}";
}

public sealed record TreatmentRow(
    Guid Id, DateOnly StartsOn, DateOnly LastDay, Guid AnimalId, string Animal, string Owner, string Diagnosis, string Medicine, string? LotNo,
    string Dose, AdministrationRoute Route, int Days, int TimesPerDay, string Veterinarian, Withdrawal Ends, string? Note, bool IsInWithdrawal)
{
    public string Plan => $"Günde {TimesPerDay} kez, {Days} gün";
    public DateOnly? Milk => Ends.Milk;
    public DateOnly? Meat => Ends.Meat;
    public DateOnly? Egg => Ends.Egg;
}
