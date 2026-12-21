using DevExpress.XtraEditors;
using VetNexus.Business.Reproduction;

namespace VetNexus.UI.Modules.Reproduction;

/// <summary>İşletme bazında süt ölçümü girişi, süt grafiği ve verim düşüşü uyarıları.</summary>
public sealed class MilkPage : ModulePage
{
    private readonly IMilkService _service;
    private readonly Choice<Guid?> _farm;
    private readonly DateInput _date;
    private readonly Choice<MilkingSession?> _session;
    private readonly DataGrid _entries = new(), _drops = new();
    private readonly TrendChart _chart = new("{V:0.#} litre"), _dropChart = new("{V:0.#} litre");
    private readonly SimpleButton _save, _farmChart;
    private readonly bool _canEdit;

    public MilkPage(IMilkService service, ICurrentUser user) : base("Süt verimi")
    {
        _service = service;
        _canEdit = user.Can(Permission.EditRecords);
        var bar = Bar();
        _farm = Filter(new Choice<Guid?>(), 260, "İşletme", bar, LoadEntries);
        _date = Filter(new DateInput(), 115, "Ölçüm günü", bar, LoadEntries);
        _session = Filter(Choices.OfEnum<MilkingSession>("Günlük toplam"), 140, "Sağım", bar, LoadEntries);
        _save = Command("Ölçümleri kaydet", Save, ButtonKind.Primary, _canEdit, bar);
        _farmChart = Command("İşletme grafiği", ShowFarm, bar: bar);

        _entries.Column("İnek", nameof(MilkEntryRow.Animal), 110).Column("Laktasyon", nameof(MilkEntryRow.LactationNo), 60, "N0")
            .Column("Son 7 gün ortalaması (litre)", nameof(MilkEntryRow.LastAverage), 90, "0.0", right: true);
        if (_canEdit) _entries.Editable("Bugünkü ölçüm (litre)", nameof(MilkEntryRow.Litres), 100, MilkMeasurement.MaxLitres, 1);
        else _entries.Column("Bugünkü ölçüm (litre)", nameof(MilkEntryRow.Litres), 100, "0.0", right: true);
        _entries.RowColor = row => row is MilkEntryRow { HasAlert: true } ? Theme.WarningBack : null;
        _entries.SelectionChanged += (_, _) =>
        {
            if (_entries.Selected<MilkEntryRow>() is { } row) ShowCurve(_chart, _service.LactationCurve(row.AnimalId));
        };

        _drops.Column("İnek", nameof(MilkDropRow.Animal), 110).Column("İşletme", nameof(MilkDropRow.Farm), 150)
            .Column("Önceki 7 gün (litre)", nameof(MilkDropRow.PreviousAverage), 90, "0.0", right: true).Column("Son 7 gün (litre)", nameof(MilkDropRow.LastAverage), 90, "0.0", right: true)
            .Column("Düşüş (%)", nameof(MilkDropRow.DropPercent), 70, "N0");
        _drops.SelectionChanged += (_, _) =>
        {
            if (_drops.Selected<MilkDropRow>() is { } row) ShowCurve(_dropChart, _service.LactationCurve(row.AnimalId));
            else _dropChart.SetPoints("", []);
        };

        var tabs = Tabs();
        Tab(tabs, "Ölçüm girişi", Split(_entries, _chart, 280, below: true), bar);
        Tab(tabs, "Verim düşüşü", Split(_drops, _dropChart, 280, below: true));
        Body.Controls.Add(tabs);
    }

    public override void Reload() => Fetch(() => (Farms: _service.Farms(), Drops: _service.Drops()), data =>
    {
        _farm.Refill(data.Farms, "İşletme seçin");
        if (_farm.Value is null && data.Farms.Count > 0) _farm.Value = data.Farms[0].Id;
        _drops.SetRows(data.Drops);
        LoadEntries();
        Idle($"{data.Drops.Count} inekte %{MilkRules.AlertRate * 100:0} üzerinde verim düşüşü var; mastitis ya da hastalık yönünden kontrol önerilir.");
    });

    private void LoadEntries()
    {
        var rows = _farm.Value is { } farm ? _service.EntryList(farm, _date.Required, _session.Value) : [];
        _entries.SetRows(rows);
        _save.Enabled = _farmChart.Enabled = rows.Count > 0;
        ShowFarm();
    }

    private void ShowFarm()
    {
        if (_farm.Value is { } farm) ShowCurve(_chart, _service.FarmCurve(farm));
        else _chart.SetPoints("", []);
    }

    private static void ShowCurve(TrendChart chart, MilkCurve curve) => chart.SetPoints(curve.Title, curve.Days.Select(d => (d.Date, d.Litres)));

    private void Save()
    {
        var rows = _entries.EditedRows<MilkEntryRow>();
        Execute(() => _service.Save(new MilkEntryForm(_farm.Value, _date.Required, _session.Value, rows)));
    }
}
