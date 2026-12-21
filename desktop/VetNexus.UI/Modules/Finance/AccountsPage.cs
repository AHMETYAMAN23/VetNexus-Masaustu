using DevExpress.XtraEditors;
using VetNexus.Business.Finance;
using VetNexus.Business.Reports;
using VetNexus.Business.Stock;

namespace VetNexus.UI.Modules.Finance;

/// <summary>Müşteri bakiyeleri; altta seçili müşterinin hareketleri, ekstresi ve borç yaşlandırması.</summary>
public sealed class AccountsPage : ModulePage
{
    private const int StatementMonths = 3;

    private readonly IAccountService _service;
    private readonly IStockSaleService _sales;
    private readonly IReportService _reports;
    private readonly StatCards _cards = new("Bugün", "Bu hafta", "Bu ay", "Açık alacak", "Bu ay net (tahsilat − gider)");
    private readonly DataGrid _grid = new(), _entries = new(), _statement = new(), _aging = new();
    private readonly SearchControl _search;
    private readonly Choice<AccountListFilter?> _filter;
    private readonly SimpleButton _cancel, _receipt;

    public AccountsPage(IAccountService service, IStockSaleService sales, IReportService reports, ICurrentUser user) : base("Cari hesap")
    {
        _service = service;
        _sales = sales;
        _reports = reports;
        var canEdit = user.Can(Permission.EditRecords);
        Command("Tahsilat al", TakePayment, ButtonKind.Primary, canEdit);
        Command("Borç / satış", () => WithAccount(account => Open(new DebtDialog(_service, _sales, account))), visible: canEdit);
        _cancel = Command("Hareketi iptal et", CancelEntry, visible: canEdit);
        _receipt = Command("Makbuz", () => WithSelected<EntryRow>(_entries, e => ReceiptDialog.Show(FindForm(), _service, _reports, e.Id)));
        Command("Ekstre", () => WithSelected<CustomerAccountRow>(_grid, c => Print(() =>
            _reports.Statement(c.CustomerId, DateOnly.FromDateTime(DateTime.Today.AddMonths(-StatementMonths)), DateOnly.FromDateTime(DateTime.Today)))));
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Müşteri, işletme ya da ilçe ara", 260, filters);
        _filter = Filter(Choices.OfEnum<AccountListFilter>(), 150, "Göster", filters);

        _grid.Column("Müşteri", nameof(CustomerAccountRow.Customer), 150).Column("İşletmeler", nameof(CustomerAccountRow.Farms), 150)
            .Column("İlçe", nameof(CustomerAccountRow.District), 70)
            .Money("Toplam borç", nameof(CustomerAccountRow.TotalDebt)).Money("Toplam tahsilat", nameof(CustomerAccountRow.TotalPayment))
            .Money("Bakiye", nameof(CustomerAccountRow.Balance)).Money("Vadesi geçen", nameof(CustomerAccountRow.Overdue))
            .Column("En eski borç (gün)", nameof(CustomerAccountRow.OldestDebtDays), 75, "N0").Date("Son tahsilat", nameof(CustomerAccountRow.LastPaymentOn))
            .Total(nameof(CustomerAccountRow.Balance)).Total(nameof(CustomerAccountRow.Overdue));
        _grid.RowColor = row => row is CustomerAccountRow { Overdue: > 0 } ? Theme.WarningBack : null;
        _grid.SelectionChanged += (_, _) => ShowSelected();
        if (canEdit) _grid.RowActivated += (_, _) => TakePayment();

        _entries.EntryColumns(withCustomer: false);
        _entries.SelectionChanged += (_, _) => UpdateCommands();
        _statement.Time("Tarih", nameof(StatementLine.Date), 80).Column("Açıklama", nameof(StatementLine.Description), 260)
            .Money("Borç", nameof(StatementLine.Debt)).Money("Ödeme", nameof(StatementLine.Payment)).Money("Bakiye", nameof(StatementLine.Balance));
        _aging.Column("Vade", nameof(AgingBucket.Label), 200).Money("Açık tutar", nameof(AgingBucket.Amount)).Total(nameof(AgingBucket.Amount));
        var tabs = Tabs();
        Tab(tabs, "Hareketler", _entries);
        Tab(tabs, "Ekstre", _statement);
        Tab(tabs, "Yaşlandırma", _aging);
        Body.Controls.Add(Split(_grid, tabs, 280, below: true));
        Body.Controls.Add(filters);
        Body.Controls.Add(_cards);
        UpdateCommands();
    }

    public override void Reload()
    {
        var (filter, search) = (_filter.Value ?? AccountListFilter.WithBalance, _search.Text);
        Fetch(() => (Summary: _service.Summary(), Rows: _service.Customers(filter, search)), data =>
        {
            ShowSummary(data.Summary);
            _grid.SetRows(data.Rows);
            ShowSelected();
            Idle($"{data.Rows.Count} müşteri");
        });
    }

    private void ShowSummary(AccountSummary s)
    {
        void Totals(int card, PeriodTotals totals) => _cards.Set(card, totals.Debt.ToMoney(), $"{totals.DebtCount} işlem · tahsilat {totals.Payment.ToMoney()}");
        Totals(0, s.Today);
        Totals(1, s.Week);
        Totals(2, s.Month);
        _cards.Set(3, s.OpenReceivables.ToMoney(), $"Vadesi geçen {s.Overdue.ToMoney()}", s.Overdue > 0);
        _cards.Set(4, s.MonthNet.ToMoney(), s.ChequesDueSoon > 0 ? $"{s.ChequesDueSoon} çek/senet vadesi 7 gün içinde" : $"Gider {s.MonthExpenses.ToMoney()}", s.MonthNet < 0);
    }

    private void ShowSelected()
    {
        if (_grid.Selected<CustomerAccountRow>() is not { } row)
        {
            Show(null);
            return;
        }

        Fetch(() => _service.GetAccount(row.CustomerId), account => Show(account.IsSuccess ? account.Value : null));
    }

    private void Show(CustomerAccount? account)
    {
        _entries.SetRows(account?.Entries ?? []);
        _statement.SetRows(account?.Statement ?? []);
        _aging.SetRows(account?.Aging ?? []);
        UpdateCommands();
    }

    private void UpdateCommands()
    {
        var entry = _entries.Selected<EntryRow>();
        _cancel.Enabled = entry is { CanCancel: true };
        _receipt.Enabled = entry is { ReceiptNo: not null };
    }

    private void WithAccount(Action<CustomerAccount> action) => WithSelected<CustomerAccountRow>(_grid, row =>
    {
        var account = _service.GetAccount(row.CustomerId);
        if (account.IsSuccess) action(account.Value);
        else Dialogs.Error(FindForm(), account.Message);
    });

    private void TakePayment() => WithAccount(account =>
    {
        var dialog = new PaymentDialog(_service, account);
        if (Open(dialog)) ReceiptDialog.Show(FindForm(), _service, _reports, dialog.PaymentId);
    });

    private void CancelEntry() => WithSelected<EntryRow>(_entries, e =>
        Execute(() => _service.Cancel(e.Id), $"\"{e.Description}\" ({(e.Debt ?? e.Payment ?? 0).ToMoney()}) ters kayıtla iptal edilecek. Emin misiniz?"));
}

internal static class EntryGrid
{
    /// <summary>Cari hareket listelerinin ortak sütunları.</summary>
    public static DataGrid EntryColumns(this DataGrid grid, bool withCustomer = true)
    {
        grid.Time("Tarih", nameof(EntryRow.Date), 85);
        if (withCustomer) grid.Column("Müşteri", nameof(EntryRow.Customer), 120);
        grid.Column("İşlem", nameof(EntryRow.Kind), 75).Column("Açıklama", nameof(EntryRow.Description), 190).Column("Hayvan", nameof(EntryRow.Animal), 85)
            .Column("Veteriner", nameof(EntryRow.Veterinarian), 90).Money("Borç", nameof(EntryRow.Debt)).Money("Tahsilat", nameof(EntryRow.Payment))
            .Date("Vade", nameof(EntryRow.DueDate)).Column("Yöntem", nameof(EntryRow.PaymentMethod), 55).Column("Makbuz", nameof(EntryRow.Receipt), 55)
            .Column("Durum", nameof(EntryRow.Status), 65);
        grid.RowColor = row => row is EntryRow { IsCancelled: true } ? Theme.Line : null;
        return grid;
    }
}
