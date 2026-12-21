using DevExpress.XtraEditors;
using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Stock;

/// <summary>Stok girişi. Karekod okutulursa kalem, lot ve son kullanma tarihi kendiliğinden dolar.</summary>
public sealed class ReceiveDialog : EditDialog
{
    private readonly IStockService _service;
    private readonly IReadOnlyList<ReceivableItem> _items;
    private readonly TextEdit _barcode, _lotNo, _supplier;
    private readonly Choice<Guid?> _item, _tank;
    private readonly DateInput _expiresOn;
    private readonly OptionalNumberInput _packages, _amount, _canister;
    private readonly NumberInput _price;
    private readonly LabelControl _message, _unitNote;
    private string _readText = "";
    private string? _gtin, _blockingError;

    public ReceiveDialog(IStockService service, Guid? itemId) : base("Stok girişi", height: 600)
    {
        _service = service;
        _items = service.ReceivableItems();
        _barcode = TextField("Barcode", "Kutudaki karekod (okutun ya da yazın)", maxLength: 300, wide: true);
        // El tarayıcısı metnin sonuna Enter ekler; pencereyi kaydetmek yerine sonraki alana geçirir.
        _barcode.EnterMoveNextControl = true;
        _barcode.Leave += (_, _) => ReadBarcode();
        _message = Note("");
        _item = Add(nameof(ReceiveForm.StockItemId), "Depo kalemi", new Choice<Guid?>().Fill(_items.Select(i => ((Guid?)i.Id, i.Name)), "Seçin"), true, wide: true);
        _lotNo = TextField(nameof(ReceiveForm.LotNo), "Lot / seri no", required: true, maxLength: 50);
        _expiresOn = Add(nameof(ReceiveForm.ExpiresOn), "Son kullanma tarihi", new DateInput(optional: true), true);
        _tank = Add(nameof(ReceiveForm.NitrogenTankId), "Azot tankı", Choices.OfLookup(service.NitrogenTanks(), "Seçin"), true);
        _canister = Add(nameof(ReceiveForm.Canister), "Kanister", new OptionalNumberInput());
        _packages = Add(nameof(ReceiveForm.Packages), "Kutu / şişe adedi", new OptionalNumberInput(1));
        _amount = Add(nameof(ReceiveForm.Amount), "ya da doğrudan miktar", new OptionalNumberInput());
        _unitNote = Note("", Theme.SuccessBack);
        _price = Add(nameof(ReceiveForm.PurchasePrice), "Birim alış fiyatı (TL)", new NumberInput(0, 0, 1_000_000, 2));
        _supplier = TextField(nameof(ReceiveForm.Supplier), "Tedarikçi", maxLength: 150);
        _item.EditValueChanged += (_, _) => ShowItem();
        foreach (var box in new[] { _packages, _amount }) box.EditValueChanged += (_, _) => ShowAmount();
        _item.Value = itemId;
        ShowItem();
    }

    private ReceivableItem? Item => _items.FirstOrDefault(i => i.Id == _item.Value);

    private void ReadBarcode()
    {
        var text = _barcode.Text.Trim();
        if (text == _readText) return;
        _readText = text;
        (_gtin, _blockingError) = (null, null);
        _message.Text = "";
        if (text.Length == 0) return;
        var result = _service.ResolveBarcode(text);
        if (!result.IsSuccess)
        {
            _blockingError = _message.Text = result.Message;
            return;
        }

        var match = result.Value;
        _gtin = match.Barcode.Gtin;
        _blockingError = match.BlockingError;
        if (match.StockItemId is not null) _item.Value = match.StockItemId;
        if (match.Barcode.LotNo is not null) _lotNo.Text = match.Barcode.LotNo;
        if (match.Barcode.ExpiresOn is not null) _expiresOn.Date = match.Barcode.ExpiresOn;
        _message.Text = string.Join(Environment.NewLine,
            new[] { match.BlockingError, match.ItemName is null ? null : $"Karekod okundu: {match.ItemName}" }.OfType<string>().Concat(match.Warnings));
    }

    private void ShowItem()
    {
        var isSemen = Item?.Type == StockType.Semen;
        ShowField(_tank, isSemen);
        ShowField(_canister, isSemen);
        ShowAmount();
    }

    private void ShowAmount()
    {
        if (Item is not { } item)
        {
            _unitNote.Text = "";
            return;
        }

        var packages = _packages.Integer ?? 0;
        _unitNote.Text = packages > 0
            ? $"Girilecek miktar: {packages} × {item.AmountPerPackage.ToAmount()} = {(packages * item.AmountPerPackage).ToAmount(item.Unit)}"
            : $"Girilecek miktar: {(_amount.Number ?? 0).ToAmount(item.Unit)}";
    }

    protected override Result Save()
    {
        ReadBarcode();
        if (_blockingError is not null) return Result.Fail(_blockingError);
        var isSemen = Item?.Type == StockType.Semen;
        return _service.Receive(new ReceiveForm
        {
            StockItemId = _item.Value, LotNo = _lotNo.Text, ExpiresOn = _expiresOn.Date, Packages = _packages.Integer, Amount = _amount.Number,
            PurchasePrice = _price.Value, Supplier = _supplier.Text, Gtin = _gtin, NitrogenTankId = isSemen ? _tank.Value : null, Canister = isSemen ? _canister.Integer : null
        });
    }
}

/// <summary>Seçili partide fire/imha ya da sayım. Tarihi geçmiş partide kalan miktarın tamamı imha edilir.</summary>
public sealed class BatchDialog : EditDialog
{
    private readonly IStockService _service;
    private readonly StockBatchRow _batch;
    private readonly bool _isCount;
    private readonly Choice<StockMovementType?>? _type;
    private readonly NumberInput? _amount;
    private readonly TextEdit _reason;

    public BatchDialog(IStockService service, StockBatchRow batch, bool isCount)
        : base($"{(isCount ? "Sayım" : batch.IsExpired ? "Süresi geçen partiyi imha et" : "Fire / imha")}: lot {batch.LotNo}", columns: 1, saveText: isCount ? "Kaydet" : "Düş")
    {
        _service = service;
        _batch = batch;
        _isCount = isCount;
        Note(isCount || !batch.IsExpired
            ? $"Partide kayıtlı miktar: {batch.AmountText}"
            : $"Son kullanma tarihi {batch.ExpiresOn.ToText()}. Partinin kalan {batch.AmountText} birimi imha edilecek.");
        if (isCount)
        {
            _amount = Add("Amount", "Sayılan miktar", new NumberInput(batch.Amount, 0, 100_000_000, 2), true);
        }
        else if (!batch.IsExpired)
        {
            _type = Add("Type", "Tür", Choices.OfEnum(null, StockMovementType.Waste, StockMovementType.Disposal), true);
            _amount = Add("Amount", "Miktar", new NumberInput(0, 0, 100_000_000, 2), true);
        }

        _reason = TextField("Reason", isCount ? "Açıklama" : "Gerekçe", required: !isCount, maxLength: 250);
    }

    protected override Result Save() => _isCount ? _service.Count(_batch.Id, _amount!.Value, _reason.Text)
        : _batch.IsExpired ? _service.DisposeExpired(_batch.Id, _reason.Text)
        : _service.Withdraw(_batch.Id, _type!.Value ?? StockMovementType.Waste, _amount!.Value, _reason.Text);
}
