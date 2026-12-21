using VetNexus.Business.People;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Reports;

/// <summary>Klinik raporları. Tek kayda ait belgeler (reçete, makbuz, onam) kendi sayfalarından yazdırılır.</summary>
public sealed class ReportsPage : ModulePage
{
    [Flags]
    private enum Inputs
    {
        None = 0,
        Period = 1,
        Day = 2,
        Customer = 4,
        Farm = 8
    }

    private sealed record Entry(string Title, string Description, Inputs Needs, Func<Result<ReportDocument>> Create);

    private readonly DataGrid _grid = new();
    private readonly DateInput _from, _to, _day;
    private readonly Choice<Guid?> _customer, _farm;
    private readonly List<Entry> _entries;

    public ReportsPage(IReportService reports, ICustomerService customers, IFarmService farms) : base("Raporlar")
    {
        Command("Önizle", Preview, ButtonKind.Primary);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var filters = Bar();
        _from = Filter(new DateInput(today.AddMonths(-3)), 115, "Dönem", filters);
        _to = Filter(new DateInput(today), 115, bar: filters);
        _day = Filter(new DateInput(today), 115, "Gün", filters);
        _customer = Filter(Choices.OfLookup(customers.Lookup(), "Müşteri seçin"), 200, "Müşteri", filters);
        _farm = Filter(Choices.OfLookup(farms.Lookup(), "Bütün işletmeler"), 200, "İşletme", filters);

        _entries =
        [
            new("Cari hesap ekstresi", "Seçilen müşterinin dönem içindeki borç ve ödemeleri, devreden bakiyesiyle", Inputs.Period | Inputs.Customer,
                () => _customer.Value is { } id ? reports.Statement(id, _from.Required, _to.Required) : Result<ReportDocument>.Fail("Önce müşteri seçin.")),
            new("Alacak yaşlandırma raporu", "Bütün müşterilerin açık borçları, gecikme süresine göre", Inputs.None, reports.Aging),
            new("Gün sonu kasa raporu", "Açılış, kapanış, tahsilat, gider ve günün işlemleri", Inputs.Day, () => reports.DayEnd(_day.Required)),
            new("Veteriner performans raporu", "Veteriner başına muayene, tedavi, operasyon, uygulama, saha işi ve ciro", Inputs.Period, () => reports.Performance(_from.Required, _to.Required)),
            new("Akılcı antibiyotik skorları", "Son 6 ayda işletmelerin antibiyotik kullanımı ve nedenleri", Inputs.None, reports.Stewardship),
            new("İşletme sağlık raporu", "Seçilen işletmede dönem içindeki işlemler, tanılar, geciken işler ve arınmalar", Inputs.Period | Inputs.Farm,
                () => _farm.Value is { } id ? reports.FarmHealth(id, _from.Required, _to.Required) : Result<ReportDocument>.Fail("Önce işletme seçin.")),
            new("Süt kullanım yasağı listesi", "Sütü tanka giremeyecek hayvanlar", Inputs.Farm, () => reports.MilkBan(_farm.Value)),
            new("Kurban kontrol listesi", "Seçilen kesim gününde et arınması sürecek hayvanlar", Inputs.Day | Inputs.Farm, () => reports.Slaughter(_day.Required, _farm.Value))
        ];
        _grid.Column("Rapor", nameof(Entry.Title), 160).Column("İçerik", nameof(Entry.Description), 420);
        _grid.SelectionChanged += (_, _) => ShowInputs();
        _grid.RowActivated += (_, _) => Preview();
        Body.Controls.Add(_grid);
        Body.Controls.Add(filters);
    }

    public override void Reload()
    {
        if (_grid.RowCount == 0) _grid.SetRows(_entries);
        ShowInputs();
        Idle("Reçete, makbuz, onam, taburcu talimatı, aşı karnesi, laboratuvar sonucu ve saha listesi kendi sayfalarından yazdırılır.");
    }

    /// <summary>Yalnız seçili raporun kullandığı bilgiler açık kalır.</summary>
    private void ShowInputs()
    {
        var needs = _grid.Selected<Entry>()?.Needs ?? Inputs.None;
        _from.Enabled = _to.Enabled = needs.HasFlag(Inputs.Period);
        _day.Enabled = needs.HasFlag(Inputs.Day);
        _customer.Enabled = needs.HasFlag(Inputs.Customer);
        _farm.Enabled = needs.HasFlag(Inputs.Farm);
    }

    private void Preview() => WithSelected<Entry>(_grid, e => Print(e.Create));
}
