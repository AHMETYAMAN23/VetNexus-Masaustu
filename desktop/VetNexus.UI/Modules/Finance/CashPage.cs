using DevExpress.XtraEditors;
using VetNexus.Business.Finance;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Finance;

/// <summary>Seçilen günün nakit kasası ve o ayın giderleri.</summary>
public sealed class CashPage : ModulePage
{
    private readonly ICashService _service;
    private readonly StatCards _cards = new("Açılış", "Nakit giriş", "Nakit çıkış", "Kapanış");
    private readonly DataGrid _payments = new(), _revenues = new(), _entries = new(), _expenses = new();
    private readonly DateInput _day;

    public CashPage(ICashService service, IReportService reports, ICurrentUser user) : base("Kasa ve giderler")
    {
        _service = service;
        var canEdit = user.Can(Permission.EditRecords);
        Command("Gider ekle", () => Open(new ExpenseDialog(_service)), ButtonKind.Primary, canEdit);
        SimpleButton cancel = Command("Gideri iptal et", () => WithSelected<ExpenseRow>(_expenses, e =>
            Execute(() => _service.CancelExpense(e.Id), $"\"{e.Description}\" gideri ({e.Amount.ToMoney()}) iptal edilsin mi?")), visible: canEdit);
        Command("Gün sonu raporu", () => Print(() => reports.DayEnd(_day!.Required)));
        ExcelCommand(_expenses).Text = "Giderleri Excel'e aktar";
        _day = Filter(new DateInput(), 120, "Gün");

        _payments.Column("Tahsilat yöntemi", nameof(PaymentMethodTotal.Method), 120).Column("Adet", nameof(PaymentMethodTotal.Count), 50, "N0")
            .Money("Tutar", nameof(PaymentMethodTotal.Amount)).Total(nameof(PaymentMethodTotal.Amount));
        _revenues.Column("Veteriner cirosu", nameof(VeterinarianRevenue.Veterinarian), 150).Column("İşlem", nameof(VeterinarianRevenue.Count), 50, "N0")
            .Money("Ciro", nameof(VeterinarianRevenue.Amount)).Total(nameof(VeterinarianRevenue.Amount));
        _entries.EntryColumns();
        _expenses.Date("Tarih", nameof(ExpenseRow.Date)).Column("Kategori", nameof(ExpenseRow.Category), 100).Column("Açıklama", nameof(ExpenseRow.Description), 220)
            .Column("Belge no", nameof(ExpenseRow.DocumentNo), 90).Column("Yöntem", nameof(ExpenseRow.Method), 60).Money("Tutar", nameof(ExpenseRow.Amount))
            .Total(nameof(ExpenseRow.Amount));

        var tabs = Tabs();
        Tab(tabs, "Günün hareketleri", _entries);
        var expenses = Tab(tabs, "Ayın giderleri", _expenses);
        cancel.Enabled = false;
        tabs.SelectedPageChanged += (_, _) => cancel.Enabled = tabs.SelectedTabPage == expenses;
        Body.Controls.Add(Split(tabs, Split(_payments, _revenues, 260, below: true), 380));
        Body.Controls.Add(_cards);
    }

    public override void Reload()
    {
        var day = _day.Required;
        var month = new DateOnly(day.Year, day.Month, 1);
        Fetch(() => (Report: _service.Report(day), Expenses: _service.Expenses(month, month.AddMonths(1).AddDays(-1))), data =>
        {
            var report = data.Report;
            _cards.Set(0, report.Opening.ToMoney(), "Önceki günlerden devreden nakit");
            _cards.Set(1, report.CashIn.ToMoney(), "Günün nakit tahsilatı");
            _cards.Set(2, report.CashOut.ToMoney(), report.CancelledCash > 0 ? $"{report.CancelledCash.ToMoney()} tahsilat iptali dahil" : "Günün nakit gideri");
            _cards.Set(3, report.Closing.ToMoney(), "Açılış + giriş − çıkış", report.Closing < 0);
            _payments.SetRows(report.Payments);
            _revenues.SetRows(report.Revenues);
            _entries.SetRows(report.Entries);
            _expenses.SetRows(data.Expenses);
            Idle($"{day.ToText()} · {report.Entries.Count} hareket, {report.Expenses.Count} gider. Kart, havale, çek ve senet kasaya girmez.");
        });
    }
}
