using VetNexus.Business.Finance;
using VetNexus.Business.People;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Finance;

/// <summary>Bütün müşterilerin borç ve tahsilat hareketleri.</summary>
public sealed class AccountEntriesPage : ModulePage
{
    private readonly IAccountService _service;
    private readonly DataGrid _grid = new();
    private readonly Choice<Period?> _period;
    private readonly DateInput _from, _to;
    private readonly Choice<Guid?> _customer, _veterinarian;
    private readonly Choice<AccountEntryKind?> _kind;

    public AccountEntriesPage(IAccountService service, ICustomerService customers, IVeterinarianService veterinarians, IReportService reports) : base("Hesap hareketleri")
    {
        _service = service;
        var receipt = Command("Makbuz", () => WithSelected<EntryRow>(_grid, e => ReceiptDialog.Show(FindForm(), _service, reports, e.Id)));
        ExcelCommand(_grid);

        var filters = Bar();
        _period = Filter(Choices.OfEnum<Period>(), 120, "Dönem", filters);
        _period.Value = Period.ThisMonth;
        var today = DateOnly.FromDateTime(DateTime.Today);
        _from = Filter(new DateInput(today.AddDays(-30)), 115, bar: filters);
        _to = Filter(new DateInput(today), 115, bar: filters);
        _customer = Filter(Choices.OfLookup(customers.Lookup(), "Tümü"), 180, "Müşteri", filters);
        _veterinarian = Filter(Choices.OfLookup(veterinarians.Lookup(), "Tümü"), 150, "Veteriner", filters);
        _kind = Filter(Choices.OfEnum<AccountEntryKind>("Tümü"), 130, "İşlem", filters);
        _period.EditValueChanged += (_, _) => ShowDates();
        ShowDates();

        _grid.EntryColumns().Total(nameof(EntryRow.Debt)).Total(nameof(EntryRow.Payment));
        _grid.SelectionChanged += (_, _) => receipt.Enabled = _grid.Selected<EntryRow>() is { ReceiptNo: not null };
        Body.Controls.Add(_grid);
        Body.Controls.Add(filters);
    }

    private void ShowDates() => _from.Visible = _to.Visible = _period.Value == Period.Custom;

    public override void Reload()
    {
        var filter = new EntryFilter(_period.Value ?? Period.ThisMonth, _from.Date, _to.Date, _customer.Value, _veterinarian.Value, _kind.Value);
        Fetch(() => _service.Entries(filter), result =>
        {
            _grid.SetRows(result.IsSuccess ? result.Value.Rows : []);
            if (!result.IsSuccess)
            {
                Idle(result.Message);
                return;
            }

            var (list, totals) = (result.Value, result.Value.Totals);
            Idle($"{list.From.ToText()} – {list.To.ToText()} · iptaller hariç {totals.DebtCount} işlem {totals.Debt.ToMoney()}, {totals.PaymentCount} tahsilat {totals.Payment.ToMoney()}");
        });
    }
}
