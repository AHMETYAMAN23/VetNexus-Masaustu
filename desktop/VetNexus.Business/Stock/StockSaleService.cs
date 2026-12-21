namespace VetNexus.Business.Stock;

public sealed record SellableItem(Guid Id, string Name, StockUnit Unit, decimal Available, decimal SalePrice)
{
    public string Text => $"{Name} (stok {Available.ToAmount(Unit)})";
}

public sealed record SaleForm(Guid CustomerId, Guid? StockItemId, decimal Quantity, decimal UnitPrice, DateOnly DueDate, string? Description = null);

/// <summary>Depodan ürün satışı: stok düşümü ve müşteri borcu birlikte yazılır.</summary>
public interface IStockSaleService
{
    IReadOnlyList<SellableItem> SellableItems();
    Result<Guid> Sell(SaleForm form);
}

internal sealed class StockSaleService(ServiceContext context) : ServiceBase(context), IStockSaleService
{
    public IReadOnlyList<SellableItem> SellableItems() => Read(uow =>
        uow.Query<StockItem>().Select(i => new SellableItem(i.Id, i.Name, i.Unit,
                i.Batches.Where(b => b.Amount > 0 && b.ExpiresOn >= Today).Sum(b => b.Amount), i.SalePrice)).ToList()
            .Where(i => i.Available > 0).OrderBy(i => i.Name, StringComparer.Create(Formatting.Turkish, true)).ToList());

    public Result<Guid> Sell(SaleForm form) => Write(Permission.EditRecords, uow =>
    {
        var item = uow.Find<StockItem>(form.StockItemId);
        var validator = new Validator()
            .Check(item is { IsDeleted: false }, nameof(form.StockItemId), "Satılacak ürün seçilmelidir.")
            .Check(form.Quantity > 0, nameof(form.Quantity), "Satış miktarı sıfırdan büyük olmalıdır.")
            .Check(form.UnitPrice > 0, nameof(form.UnitPrice), "Birim fiyat sıfırdan büyük olmalıdır.")
            .Check(form.Quantity <= 0 || form.UnitPrice <= 0 || Math.Round(form.Quantity * form.UnitPrice, 2) > 0, nameof(form.UnitPrice), "Satış tutarı en az 0,01 TL olmalıdır.")
            .MaxLength(form.Description, nameof(form.Description), "Açıklama", 300)
            .Check(uow.Find<Customer>(form.CustomerId) is { IsDeleted: false }, nameof(form.CustomerId), "Müşteri bulunamadı ya da pasif.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var debt = new AccountEntry
        {
            CustomerId = form.CustomerId, Date = Now, Type = EntryType.Debt, Amount = Math.Round(form.Quantity * form.UnitPrice, 2), DueDate = form.DueDate,
            Description = Clean(form.Description) ?? $"{item!.Name} × {form.Quantity.ToAmount(item.Unit)}", SourceType = SourceTypes.ProductSale,
            VeterinarianId = User.CurrentUser?.VeterinarianId
        };
        var deducted = new StockLedger(uow, Now, CurrentUserId).Deduct(item!, form.Quantity, StockMovementType.Sale, SourceTypes.ProductSale, debt.Id, debt.Description);
        if (!deducted.IsSuccess) return Result<Guid>.Fail(deducted.Message);
        uow.Add(debt);
        return Result<Guid>.Ok(debt.Id, $"{debt.Amount.ToMoney()} tutarında satış yapıldı (lot {string.Join(", ", deducted.Value)}).");
    });
}
