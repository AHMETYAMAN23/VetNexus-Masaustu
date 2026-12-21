using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Stock;

/// <summary>Aşı, ilaç ve sarf deposu; sağda seçili kalemin partileri ve bilgileri.</summary>
public sealed class StockPage : ModulePage
{
    private readonly IStockService _service;
    private readonly StatCards _cards = new("Tükenen kalem", "Kritik seviyede", "SKT 30 gün içinde", "SKT geçmiş, imha bekliyor");
    private readonly DataGrid _grid = new(), _batches = new(), _info = new();
    private readonly SearchControl _search;
    private readonly Choice<StockType?> _type;
    private readonly Choice<StockStatus?> _status;
    private readonly SimpleButton _edit, _withdraw, _count, _deactivate;

    public StockPage(IStockService service, ICurrentUser user) : base("Depo")
    {
        _service = service;
        var canEdit = user.Can(Permission.EditRecords);
        Command("Stok girişi", () => Open(new ReceiveDialog(_service, _grid.Selected<StockItemRow>()?.Id)), ButtonKind.Primary, canEdit);
        Command("Yeni kalem", () => Open(new StockItemDialog(_service, new StockItemForm())), visible: canEdit);
        _edit = Command("Düzenle", Edit, visible: canEdit);
        _withdraw = Command("Fire / imha", () => OpenBatch(isCount: false), visible: canEdit);
        _count = Command("Sayım", () => OpenBatch(isCount: true), visible: canEdit);
        _deactivate = Command("Kalemi kaldır", () => WithSelected<StockItemRow>(_grid, i =>
            Execute(() => _service.Deactivate(i.Id), $"{i.Name} depo listesinden kaldırılacak; geçmişi korunur. Emin misiniz?")), visible: canEdit);
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Kalem, etken madde ya da GTIN ara", 260, filters);
        _type = Filter(Choices.OfEnum<StockType>("Tümü"), 120, "Tür", filters);
        _status = Filter(Choices.OfEnum<StockStatus>("Tümü"), 140, "Durum", filters);

        _grid.Column("Kalem", nameof(StockItemRow.Name), 170).Column("Tür", nameof(StockItemRow.TypeText), 85)
            .Column("Kullanılabilir", nameof(StockItemRow.AvailableText), 80, right: true).Column("Kritik", nameof(StockItemRow.CriticalText), 55, right: true)
            .Date("En yakın SKT", nameof(StockItemRow.NearestExpiry)).Column("Durum", nameof(StockItemRow.Status), 80)
            .Column("SKT geçmiş", nameof(StockItemRow.ExpiredText), 70, right: true).Money("Satış fiyatı", nameof(StockItemRow.SalePrice), 65);
        _grid.RowColor = row => row switch
        {
            StockItemRow { Status: StockStatus.OutOfStock } => Theme.ErrorBack,
            StockItemRow { Status: StockStatus.Critical or StockStatus.ExpiringSoon } => Theme.WarningBack,
            _ => null
        };
        _grid.SelectionChanged += (_, _) => ShowSelected();
        if (canEdit) _grid.RowActivated += (_, _) => Edit();

        _batches.Column("Lot", nameof(StockBatchRow.LotNo), 75).Date("SKT", nameof(StockBatchRow.ExpiresOn)).Column("Kalan", nameof(StockBatchRow.Remaining), 75)
            .Column("Miktar", nameof(StockBatchRow.AmountText), 55, right: true).Money("Alış", nameof(StockBatchRow.PurchasePrice), 50)
            .Column("Tedarikçi", nameof(StockBatchRow.Supplier), 90).Date("Giriş", nameof(StockBatchRow.ReceivedOn)).Column("Tank", nameof(StockBatchRow.Tank), 70);
        _batches.RowColor = row => row is StockBatchRow { IsExpired: true } ? Theme.ErrorBack : null;
        _batches.SelectionChanged += (_, _) => UpdateCommands();
        _info.Column("Bilgi", nameof(DetailLine.Label), 90).Column("Değer", nameof(DetailLine.Value), 170);
        var tabs = Tabs();
        Tab(tabs, "Partiler (kullanım sırasıyla)", _batches);
        Tab(tabs, "Bilgiler", _info);
        Body.Controls.Add(Split(_grid, tabs, 520));
        Body.Controls.Add(filters);
        Body.Controls.Add(_cards);
        UpdateCommands();
    }

    public override void Reload()
    {
        var (search, type, status) = (_search.Text, _type.Value, _status.Value);
        Fetch(() => (All: _service.List(), Rows: _service.List(search, type, status)), data =>
        {
            int Count(StockStatus s) => data.All.Count(i => i.Status == s);
            _cards.Set(0, Count(StockStatus.OutOfStock).ToString(), "Kullanılabilir partisi yok", Count(StockStatus.OutOfStock) > 0);
            _cards.Set(1, Count(StockStatus.Critical).ToString(), "Kritik seviyenin altında");
            _cards.Set(2, Count(StockStatus.ExpiringSoon).ToString(), "Önce bu partileri kullanın");
            var expired = data.All.Count(i => i.ExpiredAmount > 0);
            _cards.Set(3, expired.ToString(), "Satışta ve tedavide kullanılmaz", expired > 0);
            _grid.SetRows(data.Rows);
            ShowSelected();
            Idle($"{data.Rows.Count} kalem");
        });
    }

    private void ShowSelected()
    {
        if (_grid.Selected<StockItemRow>() is not { } row)
        {
            Show(null);
            return;
        }

        Fetch(() => _service.GetDetails(row.Id), details => Show(details.IsSuccess ? details.Value : null));
    }

    private void Show(StockItemDetails? details)
    {
        _batches.SetRows(details?.Batches ?? []);
        _info.SetRows(details?.Info ?? []);
        UpdateCommands();
    }

    private void UpdateCommands()
    {
        _edit.Enabled = _deactivate.Enabled = _grid.Selected<StockItemRow>() is not null;
        _withdraw.Enabled = _count.Enabled = _batches.Selected<StockBatchRow>() is not null;
    }

    private void OpenBatch(bool isCount)
    {
        if (_batches.Selected<StockBatchRow>() is { } batch) Open(new BatchDialog(_service, batch, isCount));
    }

    private void Edit() => WithSelected<StockItemRow>(_grid, row =>
    {
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new StockItemDialog(_service, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });
}
