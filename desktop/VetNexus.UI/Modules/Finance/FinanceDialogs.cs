using DevExpress.XtraEditors;
using VetNexus.Business.Finance;
using VetNexus.Business.Stock;
using VetNexus.Business.Reports;
using VetNexus.UI.Reports;

namespace VetNexus.UI.Modules.Finance;

public sealed class PaymentDialog : EditDialog
{
    private readonly IAccountService _service;
    private readonly Guid _customerId;
    private readonly NumberInput _amount;
    private readonly Choice<PaymentMethod?> _method;
    private readonly DateInput _dueDate;
    private readonly TextEdit _bank, _serial, _description;

    public PaymentDialog(IAccountService service, CustomerAccount account) : base($"Tahsilat al: {account.Customer}")
    {
        _service = service;
        _customerId = account.CustomerId;
        Note($"Güncel bakiye: {account.Balance.ToMoney()}. Tahsilat, vadesi en eski borçtan başlayarak düşülür.", Theme.SuccessBack);
        _amount = Add(nameof(PaymentForm.Amount), "Tutar (TL)", new NumberInput(0, 0, 100_000_000, 2), true);
        _method = Add(nameof(PaymentForm.Method), "Ödeme yöntemi", Choices.OfEnum<PaymentMethod>(), true);
        _dueDate = Add(nameof(PaymentForm.ChequeDueDate), "Vade tarihi", new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(30))), true);
        _bank = TextField(nameof(PaymentForm.BankOrDebtor), "Banka / şube ya da borçlu", required: true, maxLength: 150);
        _serial = TextField(nameof(PaymentForm.SerialNo), "Seri no", required: true, maxLength: 50);
        _description = TextField(nameof(PaymentForm.Description), "Açıklama", "Tahsilat", maxLength: 300, wide: true);
        _method.EditValueChanged += (_, _) => ShowChequeFields();
        ShowChequeFields();
    }

    /// <summary>Kaydedilen tahsilat; makbuz bununla açılır.</summary>
    public Guid PaymentId { get; private set; }

    private void ShowChequeFields()
    {
        foreach (var field in new Control[] { _dueDate, _bank, _serial })
            ShowField(field, _method.Value is PaymentMethod.Cheque or PaymentMethod.PromissoryNote);
    }

    protected override Result Save()
    {
        var result = _service.TakePayment(new PaymentForm(_customerId, _amount.Value, _method.Value ?? PaymentMethod.Cash, _description.Text,
            _dueDate.Date, _bank.Text, _serial.Text));
        if (result.IsSuccess) PaymentId = result.Value;
        return result;
    }
}

/// <summary>Elle borç yazma ya da depodan ürün satışı.</summary>
public sealed class DebtDialog : EditDialog
{
    private readonly IAccountService _accounts;
    private readonly IStockSaleService _sales;
    private readonly Guid _customerId;
    private readonly IReadOnlyList<SellableItem> _items;
    private readonly Choice<string> _type;
    private readonly Choice<Guid?> _item;
    private readonly NumberInput _amount, _quantity, _unitPrice;
    private readonly DateInput _dueDate;
    private readonly TextEdit _description;
    private readonly LabelControl _total;

    public DebtDialog(IAccountService accounts, IStockSaleService sales, CustomerAccount account) : base($"Borç / satış: {account.Customer}")
    {
        _accounts = accounts;
        _sales = sales;
        _customerId = account.CustomerId;
        _items = sales.SellableItems();
        _type = Add("Type", "Tür", new Choice<string>().Fill([(SourceTypes.Treatment, "Tedavi"), (SourceTypes.ProductSale, "Ürün satışı"), ("", "Diğer")]), true);
        _amount = Add(nameof(DebtForm.Amount), "Tutar (TL)", new NumberInput(0, 0, 100_000_000, 2), true);
        _item = Add(nameof(SaleForm.StockItemId), "Ürün", new Choice<Guid?>().Fill(_items.Select(i => ((Guid?)i.Id, i.Text)), "Seçin"), true);
        _quantity = Add(nameof(SaleForm.Quantity), "Miktar", new NumberInput(1, 0, 1_000_000, 2), true);
        _unitPrice = Add(nameof(SaleForm.UnitPrice), "Birim fiyat (TL)", new NumberInput(0, 0, 1_000_000, 2), true);
        _dueDate = Add(nameof(DebtForm.DueDate), "Vade", new DateInput(DateOnly.FromDateTime(DateTime.Today).AddDays(account.DefaultDueDays)), true);
        _description = TextField(nameof(DebtForm.Description), "Açıklama", maxLength: 300, wide: true);
        _total = Note("");
        _type.EditValueChanged += (_, _) => ShowTypeFields();
        _item.EditValueChanged += (_, _) => _unitPrice.Value = _items.FirstOrDefault(i => i.Id == _item.Value)?.SalePrice ?? 0;
        foreach (var box in new[] { _quantity, _unitPrice }) box.EditValueChanged += (_, _) => ShowTotal();
        ShowTypeFields();
    }

    private bool IsSale => _type.Value == SourceTypes.ProductSale;

    private void ShowTypeFields()
    {
        ShowField(_amount, !IsSale);
        foreach (var field in new Control[] { _item, _quantity, _unitPrice }) ShowField(field, IsSale);
        _description.Properties.NullValuePrompt = IsSale ? "Boş bırakılırsa ürün ve miktar yazılır" : "";
        ShowTotal();
    }

    private void ShowTotal() => _total.Text = IsSale
        ? $"Tutar: {Math.Round(_quantity.Value * _unitPrice.Value, 2).ToMoney()}. Satış, son kullanma tarihi en yakın partiden düşülür."
        : "";

    protected override Result Save() => IsSale
        ? _sales.Sell(new SaleForm(_customerId, _item.Value, _quantity.Value, _unitPrice.Value, _dueDate.Required, _description.Text))
        : _accounts.AddDebt(new DebtForm(_customerId, _amount.Value, _description.Text, _dueDate.Required, _type.Value));
}

/// <summary>Tahsilat makbuzunun ekran görünümü.</summary>
public sealed class ReceiptDialog : EditDialog
{
    public ReceiptDialog(Receipt receipt, Action print) : base($"Tahsilat makbuzu {receipt.No:D6}", saveText: "Kapat", canCancel: false)
    {
        if (receipt.IsCancelled) Note("Bu tahsilat iptal edilmiştir.", Theme.ErrorBack);
        Section($"{receipt.Amount.ToMoney()} ({receipt.AmountInWords})");
        var lines = new List<string>
        {
            $"Müşteri: {receipt.Customer}", $"Tarih: {receipt.Date.ToText()}", $"Ödeme yöntemi: {receipt.Method.Text()}",
            $"Tahsil eden: {receipt.CollectedBy}", $"Açıklama: {receipt.Description}", $"Güncel bakiye: {receipt.CurrentBalance.ToMoney()}"
        };
        if (receipt.Cheque is not null) lines.Insert(3, receipt.Cheque);
        Note(string.Join(Environment.NewLine, lines), Theme.Surface);
        Section("Kapatılan borçlar");
        var grid = Host(new DataGrid(), 170);
        grid.Date("Tarih", nameof(ReceiptLine.Date)).Column("Açıklama", nameof(ReceiptLine.Description), 200)
            .Money("Borç", nameof(ReceiptLine.DebtAmount)).Money("Kapanan", nameof(ReceiptLine.PaidAmount));
        grid.SetRows(receipt.PaidDebts);
        Note(Receipt.Disclaimer);
        FooterButton("Yazdır / PDF", print);
    }

    protected override Result Save() => Result.Ok();

    public static void Show(IWin32Window? owner, IAccountService accounts, IReportService reports, Guid paymentId)
    {
        var receipt = accounts.GetReceipt(paymentId);
        if (!receipt.IsSuccess)
        {
            Dialogs.Info(owner, receipt.Message);
            return;
        }

        using var dialog = new ReceiptDialog(receipt.Value, () => ReportPreview.Show(owner, reports.Receipt(paymentId)));
        dialog.ShowDialog(owner);
    }
}

public sealed class ExpenseDialog : EditDialog
{
    private readonly ICashService _service;
    private readonly Choice<ExpenseCategory?> _category;
    private readonly NumberInput _amount;
    private readonly DateInput _date;
    private readonly Choice<PaymentMethod?> _method;
    private readonly TextEdit _documentNo, _description;

    public ExpenseDialog(ICashService service) : base("Gider ekle")
    {
        _service = service;
        _category = Add(nameof(ExpenseForm.Category), "Kategori", Choices.OfEnum<ExpenseCategory>(), true);
        _amount = Add(nameof(ExpenseForm.Amount), "Tutar (TL)", new NumberInput(0, 0, 100_000_000, 2), true);
        _date = Add(nameof(ExpenseForm.Date), "Tarih", new DateInput(), true);
        _method = Add(nameof(ExpenseForm.Method), "Ödeme yöntemi", Choices.OfEnum(null, PaymentMethod.Cash, PaymentMethod.Card, PaymentMethod.Transfer), true);
        _documentNo = TextField(nameof(ExpenseForm.DocumentNo), "Belge no", maxLength: 50);
        _description = TextField(nameof(ExpenseForm.Description), "Açıklama", required: true, maxLength: 300, wide: true);
    }

    protected override Result Save() => _service.AddExpense(new ExpenseForm(_category.Value ?? ExpenseCategory.Other, _amount.Value, _date.Required,
        _description.Text, _documentNo.Text, _method.Value ?? PaymentMethod.Cash));
}

public sealed class ServicePriceDialog : EditDialog
{
    private readonly IServicePriceService _service;
    private readonly ServicePriceForm _form;
    private readonly Choice<ServiceType?> _type;
    private readonly Choice<AnimalGroup?> _group;
    private readonly NumberInput _price;

    public ServicePriceDialog(IServicePriceService service, ServicePriceForm form) : base(form.Id is null ? "Yeni hizmet fiyatı" : "Hizmet fiyatını düzenle", columns: 1)
    {
        _service = service;
        _form = form;
        _type = Add(nameof(form.Service), "Hizmet", Choices.OfEnum<ServiceType>(), true);
        _type.Value = form.Service;
        _group = Add(nameof(form.AnimalGroup), "Hayvan grubu", Choices.OfEnum<AnimalGroup>("Tüm gruplar"));
        _group.Value = form.AnimalGroup;
        _price = Add(nameof(form.UnitPrice), "Birim fiyat (TL)", new NumberInput(form.UnitPrice, 0, 1_000_000, 2), true);
        Note("Kanatlıda fiyat hayvan başınadır. Gruba özel fiyat yoksa \"Tüm gruplar\" fiyatı kullanılır.");
    }

    protected override Result Save() => _service.Save(_form with { Service = _type.Value ?? default, AnimalGroup = _group.Value, UnitPrice = _price.Value });
}
