using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Stock;

public sealed class StockMovementsPage : ModulePage
{
    private readonly IStockService _service;
    private readonly DataGrid _grid = new();
    private readonly DateInput _from, _to;
    private readonly Choice<Guid?> _item;
    private readonly Choice<StockMovementType?> _type;

    public StockMovementsPage(IStockService service) : base("Stok hareketleri")
    {
        _service = service;
        ExcelCommand(_grid);
        var today = DateOnly.FromDateTime(DateTime.Today);
        _from = Filter(new DateInput(today.AddDays(-30)), 120, "Başlangıç");
        _to = Filter(new DateInput(today), 120, "Bitiş");
        _item = Filter(new Choice<Guid?>().Fill(service.ReceivableItems().Select(i => ((Guid?)i.Id, i.Name)), "Tümü"), 220, "Kalem");
        _type = Filter(Choices.OfEnum<StockMovementType>("Tümü"), 140, "Hareket");
        _grid.Time("Tarih", nameof(StockMovementRow.Date), 85).Column("Kalem", nameof(StockMovementRow.Item), 160).Column("Lot", nameof(StockMovementRow.LotNo), 80)
            .Column("Hareket", nameof(StockMovementRow.Type), 80).Column("Miktar", nameof(StockMovementRow.AmountText), 70, right: true)
            .Column("Kaynak", nameof(StockMovementRow.Source), 90).Column("Açıklama", nameof(StockMovementRow.Description), 190).Column("Kullanıcı", nameof(StockMovementRow.User), 70);
        Body.Controls.Add(_grid);
    }

    public override void Reload()
    {
        var filter = new MovementFilter(_from.Required, _to.Required, _item.Value, _type.Value);
        Fetch(() => _service.Movements(filter), result =>
        {
            _grid.SetRows(result.IsSuccess ? result.Value : []);
            Idle(result.IsSuccess ? $"{result.Value.Count} hareket" : result.Message);
        });
    }
}
