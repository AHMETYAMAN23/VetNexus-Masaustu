using DevExpress.XtraEditors;
using VetNexus.Business.People;
using VetNexus.Business.Reproduction;
using VetNexus.UI.Modules.Clinic;

namespace VetNexus.UI.Modules.Reproduction;

/// <summary>Bekleyen üreme işleri, tohumlama ve üreme kayıtları, protokoller ve gebelik istatistiği.</summary>
public sealed class ReproductionPage : ModulePage
{
    private readonly IReproductionService _service;
    private readonly IInseminationService _inseminations;
    private readonly ISyncProtocolService _protocols;
    private readonly IVeterinarianService _veterinarians;
    private readonly Guid? _currentVeterinarianId;
    private readonly StatCards _cards = new("Doğumu yaklaşan", "Gebelik muayenesi", "Kuruya ayrılacak", "Protokol adımı", "Tekrarlayan hayvan"),
        _rateCards = new("Tohumlama", "Gebelik oranı", "İlk tohumlamada", "Gebelik başına tohumlama", "Buzağılama aralığı");
    private readonly DataGrid _tasks = new(), _timeline = new(), _repeaters = new(), _repeaterTimeline = new(), _records = new(), _runs = new(), _templates = new(), _rates = new();
    private readonly SimpleButton _do, _delete, _stop, _editTemplate, _deleteTemplate;
    private readonly SearchControl _search;
    private readonly DateInput _from, _to, _rateFrom, _rateTo;
    private readonly Choice<Guid?> _farm;
    private readonly bool _canManage;

    public ReproductionPage(IReproductionService service, IInseminationService inseminations, ISyncProtocolService protocols, IVeterinarianService veterinarians, IFarmService farms,
        ICurrentUser user) : base("Üreme ve tohumlama")
    {
        (_service, _inseminations, _protocols, _veterinarians) = (service, inseminations, protocols, veterinarians);
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        var canEdit = user.Can(Permission.EditRecords);
        _canManage = user.Can(Permission.ManageSettings);
        Command("Tohumlama kaydet", () => Inseminate(null), ButtonKind.Primary, canEdit);
        Command("Olay kaydet", () => OpenEvent(ReproductionEventType.PregnancyCheck, null), visible: canEdit);
        Command("Kuruya ayır", () => DryOff(null), visible: canEdit);
        Command("Protokol başlat", () => Open(new ProtocolStartDialog(_protocols, _inseminations, _veterinarians, _currentVeterinarianId)), visible: canEdit);

        _tasks.Date("Tarih", nameof(ReproductionTask.Date)).Column("Kalan gün", nameof(ReproductionTask.DaysLeft), 50, "N0").Column("İş", nameof(ReproductionTask.Type), 110)
            .Column("Hayvan", nameof(ReproductionTask.Animal), 90).AtLeast(nameof(ReproductionTask.Animal), 120).Column("Tür", nameof(ReproductionTask.Kind), 55)
            .Column("İşletme / sahip", nameof(ReproductionTask.Owner), 130).Column("Ayrıntı", nameof(ReproductionTask.Detail), 230);
        _tasks.RowColor = row => row is ReproductionTask { DaysLeft: < 0 } ? Theme.ErrorBack : row is ReproductionTask { DaysLeft: 0 } ? Theme.WarningBack : null;
        _tasks.SelectionChanged += (_, _) => ShowTask();
        if (canEdit) _tasks.RowActivated += (_, _) => DoTask();
        TimelineColumns(_timeline);
        var taskBar = Bar();
        _do = Command("Seçili işi yap", DoTask, visible: canEdit, bar: taskBar);

        _repeaters.Column("Hayvan", nameof(RepeatBreederRow.Animal), 100).Column("Tür", nameof(RepeatBreederRow.Kind), 60).Column("İşletme / sahip", nameof(RepeatBreederRow.Owner), 150)
            .Column("Art arda tutmayan tohumlama", nameof(RepeatBreederRow.Failures), 110, "N0").Date("Son tohumlama", nameof(RepeatBreederRow.LastInsemination));
        TimelineColumns(_repeaterTimeline);
        _repeaters.SelectionChanged += (_, _) => _repeaterTimeline.SetRows(_repeaters.Selected<RepeatBreederRow>() is { } row ? _service.Timeline(row.AnimalId) : []);

        _records.Date("Tarih", nameof(ReproductionRow.Date)).Column("Hayvan", nameof(ReproductionRow.Animal), 90).AtLeast(nameof(ReproductionRow.Animal), 120)
            .Column("İşletme / sahip", nameof(ReproductionRow.Owner), 120).Column("Olay", nameof(ReproductionRow.Event), 90).Column("Ayrıntı", nameof(ReproductionRow.Detail), 230)
            .Column("Sonuç", nameof(ReproductionRow.Outcome), 90).Column("Veteriner", nameof(ReproductionRow.Veterinarian), 100);
        var recordBar = Bar();
        _search = Search("Hayvan, işletme ya da boğa ara", 230, recordBar);
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddYears(-1))), 115, "Tarih aralığı", recordBar);
        _to = Filter(new DateInput(), 115, bar: recordBar);
        _delete = Command("Son kaydı sil", () => WithSelected<ReproductionRow>(_records, r => Execute(() => _service.Delete(r.Id),
            $"{r.Animal}: {r.Date.ToText()} tarihli {r.Event.Text().ToLower(Formatting.Turkish)} kaydı silinecek; tohumlamaysa payeti ve borcu geri alınacak. Emin misiniz?")),
            ButtonKind.Danger, canEdit, recordBar);
        ExcelCommand(_records, recordBar);

        _runs.Column("Protokol", nameof(ProtocolRunRow.Protocol), 120).Column("Hayvan", nameof(ProtocolRunRow.Animal), 100).Date("Başlangıç", nameof(ProtocolRunRow.StartsOn))
            .Column("Adım", nameof(ProtocolRunRow.Progress), 50).Date("Sıradaki adım", nameof(ProtocolRunRow.NextDate)).Column("Durum", nameof(ProtocolRunRow.Status), 80)
            .Column("Veteriner", nameof(ProtocolRunRow.Veterinarian), 100);
        _runs.SelectionChanged += (_, _) => ShowRun();
        _templates.Column("Şablon", nameof(ProtocolRow.Name), 100).Column("Adımlar", nameof(ProtocolRow.Steps), 380);
        var protocolBar = Bar();
        _stop = Command("Protokolü durdur", () => WithSelected<ProtocolRunRow>(_runs, r => Execute(() => _protocols.Stop(r.Id), $"{r.Animal} için {r.Protocol} protokolünün kalan adımları kaldırılacak. Emin misiniz?")),
            ButtonKind.Danger, canEdit, protocolBar);
        Command("Yeni şablon", () => OpenTemplate(new ProtocolForm()), visible: _canManage, bar: protocolBar);
        _editTemplate = Command("Şablonu düzenle", () => WithSelected<ProtocolRow>(_templates, t => OpenTemplate(t.Form)), visible: _canManage, bar: protocolBar);
        _deleteTemplate = Command("Şablonu sil", () => WithSelected<ProtocolRow>(_templates, t => Execute(() => _protocols.DeleteTemplate(t.Id), $"{t.Name} şablonu silinecek. Emin misiniz?")),
            visible: _canManage, bar: protocolBar);

        _rates.Column("Gruplama", nameof(InseminationRate.Group), 90).Column("Ad", nameof(InseminationRate.Name), 160).Column("Tohumlama", nameof(InseminationRate.Total), 70, "N0")
            .Column("Sonuçlanan", nameof(InseminationRate.Concluded), 70, "N0").Column("Gebe", nameof(InseminationRate.Pregnant), 60, "N0")
            .Column("Gebelik oranı (%)", nameof(InseminationRate.Rate), 80, "N0");
        var rateBar = Bar();
        _rateFrom = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddYears(-1))), 115, "Tohumlama tarihi", rateBar, ShowRates);
        _rateTo = Filter(new DateInput(), 115, bar: rateBar, onChange: ShowRates);
        _farm = Filter(Choices.OfLookup(farms.Lookup(), "Tüm işletmeler"), 210, "İşletme", rateBar, ShowRates);

        var tabs = Tabs();
        Tab(tabs, "Yapılacaklar", Split(_tasks, _timeline, 230, below: true), taskBar);
        Tab(tabs, "Tekrarlayanlar", Split(_repeaters, _repeaterTimeline, 260, below: true));
        Tab(tabs, "Kayıtlar", _records, recordBar);
        Tab(tabs, "Protokoller", Split(_runs, _templates, 230, below: true), protocolBar);
        Tab(tabs, "Gebelik istatistiği", _rates, _rateCards, rateBar);
        Body.Controls.Add(tabs);
        Body.Controls.Add(_cards);
        ShowTask();
        ShowRun();
    }

    private static void TimelineColumns(DataGrid grid)
    {
        grid.Date("Tarih", nameof(TimelineRow.Date)).Column("Olay", nameof(TimelineRow.Event), 110).Column("Ayrıntı", nameof(TimelineRow.Detail), 300)
            .Column("Durum", nameof(TimelineRow.Status), 70);
        grid.RowColor = row => row is TimelineRow { IsPlanned: true } ? Theme.WarningBack : null;
    }

    public override void Reload()
    {
        var (from, to, search) = (_from.Required, _to.Required, _search.Text);
        Fetch(() => (Board: _service.Board(), Records: _service.List(from, to, search), Runs: _protocols.Runs(), Templates: _protocols.Templates()), data =>
        {
            var tasks = data.Board.Tasks;
            foreach (var (type, index) in Enum.GetValues<ReproductionTaskType>().Select((t, i) => (t, i)))
            {
                var late = tasks.Count(t => t.Type == type && t.DaysLeft < 0);
                _cards.Set(index, tasks.Count(t => t.Type == type).ToString(), late > 0 ? $"{late} gecikmiş" : "bugün ve 7 gün içinde", late > 0);
            }

            _cards.Set(4, data.Board.RepeatBreeders.Count.ToString(), $"en az {InseminationRules.RepeatBreederThreshold} tohumlama tutmadı", data.Board.RepeatBreeders.Count > 0);
            _tasks.SetRows(tasks);
            _repeaters.SetRows(data.Board.RepeatBreeders);
            _records.SetRows(data.Records);
            _runs.SetRows(data.Runs);
            _templates.SetRows(data.Templates);
            _delete.Enabled = data.Records.Count > 0;
            _editTemplate.Enabled = _deleteTemplate.Enabled = data.Templates.Count > 0;
            ShowTask();
            ShowRun();
            Idle($"{tasks.Count:N0} iş · {data.Records.Count:N0} kayıt. Kırmızı satır gecikmiş, sarı satır bugünkü iştir.");
            ShowRates();
        });
    }

    private void ShowRates()
    {
        var statistics = _service.Statistics(_rateFrom.Required, _rateTo.Required, _farm.Value);
        static string Percent(decimal? rate) => rate is { } value ? $"%{value:0}" : "—";
        _rateCards.Set(0, statistics.Overall.Total.ToString(), $"{statistics.Overall.Concluded} sonuçlandı");
        _rateCards.Set(1, Percent(statistics.Overall.Rate), $"{statistics.Overall.Pregnant} gebe");
        _rateCards.Set(2, Percent(statistics.First.Rate), $"{statistics.First.Concluded} sonuçlanan");
        _rateCards.Set(3, statistics.PerPregnancy?.ToString("0.0#") ?? "—", "sonuçlananlar üzerinden");
        _rateCards.Set(4, statistics.CalvingInterval is { } days ? $"{days} gün" : "—", "ardışık doğumlar arası");
        _rates.SetRows(statistics.Rows);
    }

    private void ShowTask()
    {
        var task = _tasks.Selected<ReproductionTask>();
        _do.Enabled = task is not null;
        _do.Text = task switch
        {
            { Type: ReproductionTaskType.Birth } => "Doğum kaydet",
            { Type: ReproductionTaskType.PregnancyCheck } => "Muayene sonucu gir",
            { Type: ReproductionTaskType.DryOff } => "Kuruya ayır",
            { IsInsemination: true } => "Tohumlama kaydet",
            { Type: ReproductionTaskType.Protocol } => "İlacı uygula",
            _ => "Seçili işi yap"
        };
        _timeline.SetRows(task is null ? [] : _service.Timeline(task.AnimalId));
    }

    private void ShowRun() => _stop.Enabled = _runs.Selected<ProtocolRunRow>() is { } run && run.Completed < run.Total;

    private void DoTask() => WithSelected<ReproductionTask>(_tasks, task =>
    {
        if (task.Type == ReproductionTaskType.Birth) OpenEvent(ReproductionEventType.Birth, task.AnimalId);
        else if (task.Type == ReproductionTaskType.PregnancyCheck) OpenEvent(ReproductionEventType.PregnancyCheck, task.AnimalId);
        else if (task.Type == ReproductionTaskType.DryOff) DryOff(task.AnimalId);
        else if (task.IsInsemination) Inseminate(task.AnimalId);
        else Open(new ProtocolStepDialog(_protocols, _veterinarians, task, _currentVeterinarianId));
    });

    private void Inseminate(Guid? animalId) => Open(new InseminationDialog(_inseminations, _veterinarians, animalId, _currentVeterinarianId));

    private void OpenEvent(ReproductionEventType type, Guid? animalId) => Open(new ReproductionEventDialog(_service, _veterinarians, type, animalId, _currentVeterinarianId));

    private void DryOff(Guid? animalId) => Open(new DryOffDialog(_service, _veterinarians, animalId, _currentVeterinarianId));

    private void OpenTemplate(ProtocolForm form) => Open(new ProtocolTemplateDialog(_protocols, form));
}
