using VetNexus.Business.Clinic;
using VetNexus.Business.People;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Arınmadaki hayvanlar ve kurban (kesim) öncesi et arınması kontrolü.</summary>
public sealed class WithdrawalsPage : ModulePage
{
    private readonly IWithdrawalService _service;
    private readonly StatCards _cards = new("Arınmada", "Süt yasaklı", "Et yasaklı", "Yumurta yasaklı", "Bugün biten");
    private readonly DataGrid _active = new(), _ending = new(), _slaughter = new();
    private readonly Choice<Guid?> _farm;
    private readonly DateInput _day;

    public WithdrawalsPage(IWithdrawalService service, IFarmService farms, IReportService reports) : base("Arınma takvimi")
    {
        _service = service;
        var feast = service.NextFeast();
        var filters = Bar();
        _farm = Filter(Choices.OfLookup(farms.Lookup(), "Bütün işletmeler"), 220, "İşletme", filters);
        var footnote = Theme.Label(IWithdrawalService.Footnote, Theme.SmallFont, Theme.MutedText);
        footnote.Margin = new Padding(12, 11, 0, 0);
        filters.Controls.Add(footnote);

        _active.Column("Hayvan", nameof(WithdrawalRow.Animal), 95).Column("Tür", nameof(WithdrawalRow.Kind), 50).Column("İşletme / sahip", nameof(WithdrawalRow.Owner), 130)
            .Column("Süt kullanılamaz", nameof(WithdrawalRow.Milk), 110).Column("Et kullanılamaz", nameof(WithdrawalRow.Meat), 110)
            .Column("Yumurta kullanılamaz", nameof(WithdrawalRow.Egg), 110).Column("İlaç", nameof(WithdrawalRow.Medicines), 150).Column("Tanı", nameof(WithdrawalRow.Diagnoses), 130);
        _ending.Column("Hayvan", nameof(WithdrawalRow.Animal), 95).Column("Tür", nameof(WithdrawalRow.Kind), 50).Column("İşletme / sahip", nameof(WithdrawalRow.Owner), 130)
            .Column("Bugünden itibaren kullanılabilir", nameof(WithdrawalRow.EndedProducts), 170).Column("İlaç", nameof(WithdrawalRow.Medicines), 170);
        _slaughter.Column("Hayvan", nameof(WithdrawalRow.Animal), 95).Column("Tür", nameof(WithdrawalRow.Kind), 50).Column("İşletme / sahip", nameof(WithdrawalRow.Owner), 130)
            .Date("Kesime uygun olduğu gün", nameof(WithdrawalRow.MeatEnd)).Column("İlaç", nameof(WithdrawalRow.Medicines), 170).Column("Tanı", nameof(WithdrawalRow.Diagnoses), 140);

        var slaughterBar = Bar();
        _day = Filter(new DateInput(feast.Day), 115, "Kesim günü", slaughterBar);
        Command("Bayram gününü seç", () => _day.Date = feast.Day, bar: slaughterBar);
        Command("Listeyi yazdır", () => Print(() => reports.Slaughter(_day.Required, _farm.Value)), bar: slaughterBar);
        ExcelCommand(_slaughter, slaughterBar);
        var note = Theme.Label($"Sıradaki Kurban Bayramı: {feast.Day.ToText()} ({feast.DaysLeft} gün){(feast.IsEstimate ? ", tahmini" : "")}. "
            + "Listedekilerin et arınması kesim gününde hâlâ sürüyor olacak.", Theme.SmallFont, Theme.MutedText);
        note.Margin = new Padding(8, 11, 0, 0);
        slaughterBar.Controls.Add(note);

        var activeBar = Bar();
        Command("Süt yasağı listesi", () => Print(() => reports.MilkBan(_farm.Value)), bar: activeBar);
        ExcelCommand(_active, activeBar);
        var tabs = Tabs();
        Tab(tabs, "Arınmadakiler", _active, activeBar);
        Tab(tabs, "Bugün bitenler", _ending);
        Tab(tabs, "Kurban kontrolü", _slaughter, slaughterBar);
        Body.Controls.Add(tabs);
        Body.Controls.Add(filters);
        Body.Controls.Add(_cards);
    }

    public override void Reload()
    {
        var (farm, day) = (_farm.Value, _day.Required);
        Fetch(() => (Calendar: _service.Calendar(farm), Slaughter: _service.SlaughterCheck(day, farm)), data =>
        {
            var active = data.Calendar.Active;
            _cards.Set(0, active.Count.ToString("N0"), "Hayvan ya da parti", active.Count > 0);
            _cards.Set(1, active.Count(r => r.Ends.Milk is not null).ToString("N0"), "Sütü kullanılamaz");
            _cards.Set(2, active.Count(r => r.Ends.Meat is not null).ToString("N0"), "Kesilemez");
            _cards.Set(3, active.Count(r => r.Ends.Egg is not null).ToString("N0"), "Yumurtası satılamaz");
            _cards.Set(4, data.Calendar.EndingToday.Count.ToString("N0"), "Yeniden kullanılabilir");
            _active.SetRows(active);
            _ending.SetRows(data.Calendar.EndingToday);
            _slaughter.SetRows(data.Slaughter);
            Idle($"{active.Count:N0} arınmada · {day.ToText()} için kesime uygun olmayan {data.Slaughter.Count:N0}");
        });
    }
}
