using DevExpress.XtraEditors;
using VetNexus.Business.Field;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Field;

/// <summary>Bekleyen saha işlerinden günün rotasını kurma ve kayıtlı planları izleme.</summary>
public sealed class FieldPlanPage : ModulePage
{
    /// <summary>İşletme satırı ve o işletmeden seçilen iş sayısı.</summary>
    private sealed class FarmLine(PoolFarm farm)
    {
        public PoolFarm Farm => farm;
        public int SelectedCount { get; set; }
        public string Selected => SelectedCount == 0 ? "" : $"{SelectedCount}/{farm.Tasks.Count}";
        public string Name => farm.Name;
        public string Animals => farm.Animals;
        public string Work => farm.Work;
        public string Time => farm.Minutes.ToDuration();
        public RiskLevel Risk => farm.Risk;
        public int Priority => farm.Priority;
    }

    private readonly IFieldPlanService _service;
    private readonly FieldSelection _selection;
    private readonly DataGrid _farms = new(), _works = new(), _stops = new(), _plans = new(), _tasks = new();
    private readonly Choice<Guid?> _veterinarian, _planVeterinarian;
    private readonly DateInput _date, _from, _to;
    private readonly Choice<bool> _separate;
    private readonly LabelControl _summary = Theme.Label("", Theme.SmallFont);
    private readonly SimpleButton _suggest, _dedicate, _calculate, _save, _toggle, _up, _down, _auto;
    private readonly HashSet<string> _selected = [];
    private List<FarmLine> _lines = [];
    private FieldRoute? _route;
    private List<Guid>? _order;
    private string _explanation = "";
    private bool _isDedicated, _isFilling;

    public FieldPlanPage(IFieldPlanService service, FieldSelection selection, IReportService reports, ICurrentUser user) : base("Saha planı")
    {
        (_service, _selection) = (service, selection);
        var canEdit = user.Can(Permission.EditRecords);
        var veterinarians = service.Veterinarians();

        var filters = Bar();
        _veterinarian = Filter(Choices.OfLookup(veterinarians, "Seçin"), 170, "Veteriner", filters, ChangeDay);
        _date = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(1))), 115, "Plan günü", filters, ChangeDay);
        _separate = Filter(new Choice<bool>().Fill([(false, "Günün sonuna"), (true, "Ayrı tura")]), 130, "Şüpheli işletmeler", filters, () =>
        {
            if (_route is not null) Calculate();
        });
        _separate.Value = false;
        _veterinarian.Value = veterinarians.Any(v => v.Id == user.CurrentUser?.VeterinarianId) ? user.CurrentUser?.VeterinarianId : veterinarians.FirstOrDefault()?.Id;
        _suggest = Command("Otomatik öneri", Suggest, ButtonKind.Primary, bar: filters);
        _dedicate = Command("Seçili işletmeye gün ayır", Dedicate, bar: filters);
        _toggle = Command("İşletmeyi ekle / çıkar", Toggle, bar: filters);

        _farms.Column("Seçili iş", nameof(FarmLine.Selected), 55).Column("İşletme", nameof(FarmLine.Name), 150)
            .Column("Hayvanlar", nameof(FarmLine.Animals), 95).Column("İşler", nameof(FarmLine.Work), 230).Column("Süre", nameof(FarmLine.Time), 80)
            .Column("Risk", nameof(FarmLine.Risk), 70).Column("Öncelik", nameof(FarmLine.Priority), 55, "N0");
        _farms.RowColor = row => row is FarmLine line ? line.SelectedCount > 0 ? Theme.SuccessBack : BackOf(line.Farm.Biosecurity) : null;
        _farms.SelectionChanged += (_, _) => ShowWorks();
        _farms.RowActivated += (_, _) => Toggle();
        _works.EnableChecks().Column("İş", nameof(FieldWork.Label), 130).Column("Hayvan", nameof(FieldWork.Animal), 100).Column("Vade", nameof(FieldWork.Status), 95);
        _works.CheckedChanged += (_, _) => ReadWorks();

        _stops.Column("Tur", nameof(FieldStop.TourNo), 35, "N0").Column("Sıra", nameof(FieldStop.Order), 35, "N0").Column("Varış", nameof(FieldStop.Arrival), 50, "HH:mm")
            .Column("İşletme", nameof(FieldStop.Farm), 130).Column("Yer", nameof(FieldStop.Place), 120).Column("Biyogüvenlik", nameof(FieldStop.Biosecurity), 80)
            .Column("İşler", nameof(FieldStop.Work), 230).Column("İş süresi", nameof(FieldStop.WorkTime), 75).Column("Yol (km)", nameof(FieldStop.Km), 55, "0.0", right: true)
            .Column("Kalan", nameof(FieldStop.LeftText), 90);
        _stops.RowColor = row => row is FieldStop stop ? BackOf(stop.Biosecurity) : null;
        _stops.SelectionChanged += (_, _) => EnableRoute();
        var routeBar = Bar();
        _calculate = Command("Rotayı hesapla", () =>
        {
            (_order, _isDedicated, _explanation) = (null, false, "");
            Calculate();
        }, bar: routeBar);
        _up = Command("Yukarı", () => MoveStop(-1), bar: routeBar);
        _down = Command("Aşağı", () => MoveStop(1), bar: routeBar);
        _auto = Command("Otomatik sırala", () =>
        {
            _order = null;
            Calculate();
        }, bar: routeBar);
        _save = Command("Planı kaydet", Save, ButtonKind.Primary, canEdit, routeBar);
        ExcelCommand(_stops, routeBar);
        _summary.Dock = DockStyle.Top;
        _summary.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _summary.Padding = new Padding(4, 0, 4, 6);
        _stops.Dock = DockStyle.Fill;
        var route = new Panel();
        route.Controls.AddRange([_stops, _summary, routeBar]);

        _plans.Date("Tarih", nameof(FieldPlanRow.Date)).Column("Veteriner", nameof(FieldPlanRow.Veterinarian), 110).Column("İşletme", nameof(FieldPlanRow.Farms), 50, "N0")
            .Column("Yapılan iş", nameof(FieldPlanRow.Progress), 65).Column("Yol (km)", nameof(FieldPlanRow.Km), 60, "0.0").Column("Süre", nameof(FieldPlanRow.Duration), 80);
        _plans.SelectionChanged += (_, _) => ShowTasks();
        _tasks.EnableChecks().Column("Tur", nameof(FieldTaskRow.TourNo), 35, "N0").Column("Sıra", nameof(FieldTaskRow.Order), 35, "N0").Column("İşletme", nameof(FieldTaskRow.Farm), 120)
            .Column("Yer", nameof(FieldTaskRow.Place), 110).Column("İş", nameof(FieldTaskRow.Task), 220).Column("Biyogüvenlik", nameof(FieldTaskRow.Biosecurity), 80)
            .Column("Durum", nameof(FieldTaskRow.Status), 75);
        _tasks.RowColor = row => row is FieldTaskRow { Status: FieldTaskStatus.Completed } ? Theme.SuccessBack : null;
        var planBar = Bar();
        Command("Yapıldı", () => Mark(FieldTaskStatus.Completed), ButtonKind.Primary, canEdit, planBar);
        Command("Ertelendi", () => Mark(FieldTaskStatus.Postponed), visible: canEdit, bar: planBar);
        Command("Bekliyor", () => Mark(FieldTaskStatus.Pending), visible: canEdit, bar: planBar);
        Command("Planı sil", () => WithSelected<FieldPlanRow>(_plans, p => Execute(() => _service.Delete(p.Id),
            $"{p.Veterinarian} için {p.Date.ToText()} tarihli saha planı silinecek. Bu işlem geri alınamaz. Emin misiniz?")), ButtonKind.Danger, canEdit, planBar);
        Command("Saha listesi", () => WithSelected<FieldPlanRow>(_plans, p => Print(() => reports.FieldList(p.Id))), bar: planBar);
        ExcelCommand(_tasks, planBar);
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-30))), 115, "Tarih aralığı", planBar);
        _to = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(30))), 115, bar: planBar);
        _planVeterinarian = Filter(Choices.OfLookup(veterinarians, "Tümü"), 170, "Veteriner", planBar);

        var tabs = Tabs();
        Tab(tabs, "Plan kur", Split(Split(_farms, _works, 370), route, 300, below: true), filters);
        Tab(tabs, "Kayıtlı planlar", Split(_plans, _tasks, 720), planBar);
        Body.Controls.Add(tabs);
    }

    private static Color? BackOf(BiosecurityClass value) => value switch
    {
        BiosecurityClass.Suspicious => Theme.ErrorBack, BiosecurityClass.Monitored => Theme.WarningBack, _ => null
    };

    public override void Reload()
    {
        var (vet, date, extra) = (_veterinarian.Value, _date.Required, _selection.Farms.ToList());
        var (from, to, planVet) = (_from.Required, _to.Required, _planVeterinarian.Value);
        Fetch(() => (Pool: vet is { } id ? _service.Pool(id, date, extra) : null, Plans: _service.Plans(from, to, planVet)), data =>
        {
            _plans.SetRows(data.Plans);
            ShowTasks();
            _lines = (data.Pool?.Farms ?? []).Select(f => new FarmLine(f)).ToList();
            if (_route is null) _selected.UnionWith(_lines.Where(l => extra.Contains(l.Farm.Id)).SelectMany(l => l.Farm.Tasks).Select(t => t.Key));
            _selected.IntersectWith(_lines.SelectMany(l => l.Farm.Tasks).Select(t => t.Key).ToList());
            foreach (var line in _lines) Count(line);
            _farms.SetRows(_lines);
            ShowWorks();
            ShowRoute();
            Idle(vet is null ? "Veteriner seçin." : data.Pool!.Obstacle ?? $"{_lines.Count} işletmede {_lines.Sum(l => l.Farm.Tasks.Count)} bekleyen iş: gecikenler ve plan gününden 14 gün "
                + "sonrasına kadar vadesi gelenler.");
        });
    }

    private void ChangeDay()
    {
        _selected.Clear();
        ClearRoute();
        Reload();
    }

    private void ClearRoute() => (_route, _order, _explanation, _isDedicated) = (null, null, "", false);

    // --- Seçim ---

    private void Count(FarmLine line) => line.SelectedCount = line.Farm.Tasks.Count(t => _selected.Contains(t.Key));

    private void ShowWorks()
    {
        _isFilling = true;
        _works.SetRows(_farms.Selected<FarmLine>()?.Farm.Tasks ?? []);
        _works.SetChecked<FieldWork>(w => _selected.Contains(w.Key));
        _isFilling = false;
        _dedicate.Enabled = _toggle.Enabled = _suggest.Enabled = _farms.RowCount > 0;
    }

    private void ReadWorks()
    {
        if (_isFilling || _farms.Selected<FarmLine>() is not { } line) return;
        _selected.ExceptWith(line.Farm.Tasks.Select(t => t.Key));
        _selected.UnionWith(_works.Checked<FieldWork>().Select(w => w.Key));
        SelectionMade(line);
    }

    private void Toggle() => WithSelected<FarmLine>(_farms, line =>
    {
        var keys = line.Farm.Tasks.Select(t => t.Key).ToList();
        if (line.SelectedCount == keys.Count) _selected.ExceptWith(keys);
        else _selected.UnionWith(keys);
        SelectionMade(line);
        ShowWorks();
    });

    private void SelectionMade(FarmLine line)
    {
        Count(line);
        _farms.RefreshDataSource();
        ClearRoute();
        ShowRoute();
    }

    // --- Rota ---

    private FieldRequest Request() => new(_veterinarian.Value, _date.Required, _selected.ToList()) { SeparateTour = _separate.Value, Order = _order, IsDedicated = _isDedicated };

    private void Calculate()
    {
        var request = Request();
        RunAsync(() => Task.FromResult(_service.Route(request)), result =>
        {
            if (!result.IsSuccess) Dialogs.Error(FindForm(), result.Message);
            else _route = result.Value;
            ShowRoute();
        });
    }

    private void Suggest()
    {
        if (_veterinarian.Value is not { } vet) return;
        var (date, separate, extra) = (_date.Required, _separate.Value, _selection.Farms.ToList());
        RunAsync(() => Task.FromResult(_service.Suggest(vet, date, separate, extra)), Apply);
    }

    private void Dedicate() => WithSelected<FarmLine>(_farms, line =>
    {
        var (vet, date) = (_veterinarian.Value!.Value, _date.Required);
        RunAsync(() => Task.FromResult(_service.Dedicate(vet, date, line.Farm.Id)), Apply);
    });

    private void Apply(Result<FieldSuggestion> result)
    {
        if (!result.IsSuccess)
        {
            Dialogs.Error(FindForm(), result.Message);
            return;
        }

        _selected.Clear();
        _selected.UnionWith(result.Value.Keys);
        (_route, _order, _explanation, _isDedicated) = (result.Value.Route, null, result.Value.Explanation, result.Value.IsDedicated);
        foreach (var line in _lines) Count(line);
        _farms.RefreshDataSource();
        ShowWorks();
        ShowRoute();
    }

    private void ShowRoute()
    {
        _stops.SetRows(_route?.Stops ?? []);
        var lines = new List<string>();
        if (_route is { } route)
        {
            lines.Add(route.Main.Summary);
            if (route.Separate is { } separate) lines.Add($"Ayrı tur: {separate.Summary}");
            if (_explanation.Length > 0) lines.Add(_explanation);
            lines.AddRange(route.Main.Warnings.Concat(route.Separate?.Warnings ?? []).Distinct().Select(w => "⚠ " + w));
        }
        else lines.Add(_selected.Count == 0 ? "İşletme seçin ya da otomatik öneri alın." : $"{_selected.Count} iş seçili. Rotayı hesaplayın.");
        _summary.Text = string.Join(Environment.NewLine, lines);
        _calculate.Enabled = _selected.Count > 0;
        EnableRoute();
    }

    private void EnableRoute()
    {
        var stop = _stops.Selected<FieldStop>();
        _save.Enabled = _route is not null;
        _auto.Enabled = _order is not null;
        _up.Enabled = stop is { TourNo: 1, Order: > 1 };
        _down.Enabled = stop is { TourNo: 1 } && stop.Order < _route!.Main.Stops.Count;
    }

    private void MoveStop(int step)
    {
        if (_route is null || _stops.Selected<FieldStop>() is not { TourNo: 1 } stop) return;
        var order = _route.Main.Stops.Select(s => s.FarmId).ToList();
        order.RemoveAt(stop.Order - 1);
        order.Insert(stop.Order - 1 + step, stop.FarmId);
        (_order, _explanation) = (order, "");
        Calculate();
    }

    private void Save()
    {
        var request = Request();
        var replaces = _service.Plans(request.Date, request.Date, request.VeterinarianId).Count > 0;
        if (!Execute(() => _service.Save(request) is { IsSuccess: false } failed ? Result.Fail(failed.Message) : Result.Ok($"{request.Date.ToText()} saha planı kaydedildi."),
                replaces ? "Bu veterinerin aynı gün için kayıtlı planı var. Yeni plan onun yerine geçecek. Emin misiniz?" : null)) return;
        _selection.Farms.Clear();
    }

    // --- Kayıtlı planlar ---

    private void ShowTasks() => _tasks.SetRows(_plans.Selected<FieldPlanRow>() is { } plan ? _service.Tasks(plan.Id) : []);

    private void Mark(FieldTaskStatus status)
    {
        var ids = _tasks.Checked<FieldTaskRow>().Select(t => t.Id).ToList();
        Execute(() => _service.SetStatus(ids, status));
    }
}
