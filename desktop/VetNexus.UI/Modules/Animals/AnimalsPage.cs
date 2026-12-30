using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;
using VetNexus.UI.Modules.Clinic;
using VetNexus.UI.Modules.Preventive;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Animals;

/// <summary>Hayvan ve kanatlı partisi listesi; sağda seçili kaydın künyesi ve geçmişi.</summary>
public sealed class AnimalsPage : ModulePage
{
    private readonly IAnimalService _service;
    private readonly IAnimalExitService _exits;
    private readonly IAnimalSeriesService _series;
    private readonly IAnimalMeasurementService _measurements;
    private readonly IFarmService _farms;
    private readonly ICustomerService _customers;
    private readonly IVeterinarianService _veterinarians;
    private readonly IPreventiveService _preventive;
    private readonly IExaminationService _examinations;
    private readonly ITreatmentService _treatments;
    private readonly IStockService _stock;
    private readonly IExoticService _exotics;
    private readonly Guid? _currentVeterinarianId;
    private readonly DataGrid _grid = new(), _info = new(), _history = new(), _schedule = new();
    private readonly SearchControl _search;
    private readonly Choice<AnimalKind?> _kind;
    private readonly Choice<Guid?> _farm;
    private readonly CheckEdit _includeInactive;
    private readonly SimpleButton _edit, _weight, _preventiveApply, _examine, _treat, _deaths, _exit;

    public AnimalsPage(IAnimalService service, IAnimalExitService exits, IAnimalSeriesService series, IAnimalMeasurementService measurements,
        IFarmService farms, ICustomerService customers, IVeterinarianService veterinarians, IPreventiveService preventive,
        IExaminationService examinations, ITreatmentService treatments, IStockService stock, IExoticService exotics, IReportService reports, ICurrentUser user) : base("Hayvanlar")
    {
        (_service, _exits, _series, _measurements) = (service, exits, series, measurements);
        (_farms, _customers, _veterinarians, _preventive) = (farms, customers, veterinarians, preventive);
        (_examinations, _treatments, _stock, _exotics) = (examinations, treatments, stock, exotics);
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        var canEdit = user.Can(Permission.EditAnimals);

        Command("Yeni hayvan", AddAnimal, ButtonKind.Primary, canEdit);
        Command("Seri ekle", () => Open(new AnimalSeriesDialog(_series, _service, _farms, _farm!.Value)), visible: canEdit);
        _edit = Command("Düzenle", Edit, visible: canEdit);
        _weight = Command("Kilo ekle", () => WithSelected<AnimalRow>(_grid, a => Open(new WeightDialog(_measurements, _veterinarians, a, _currentVeterinarianId))),
            visible: user.Can(Permission.EditRecords));
        _preventiveApply = Command("Koruyucu uygula", ApplyPreventive, visible: user.Can(Permission.EditRecords));
        _examine = Command("Muayene", () => WithSelected<AnimalRow>(_grid, a => Open(new ExaminationDialog(_examinations, _service, _veterinarians,
            new ExaminationForm { AnimalId = a.Id, Date = DateTime.Now, VeterinarianId = _currentVeterinarianId }))), visible: user.Can(Permission.EditRecords));
        _treat = Command("Tedavi", () => WithSelected<AnimalRow>(_grid, a => Open(new TreatmentDialog(_treatments, _stock, _service, _veterinarians, _exotics,
            new TreatmentForm { AnimalId = a.Id, VeterinarianId = _currentVeterinarianId }))), visible: user.Can(Permission.EditRecords));
        _deaths = Command("Ölüm kaydet", () => WithSelected<AnimalRow>(_grid, a => Open(new FlockDeathDialog(_measurements, a))), visible: user.Can(Permission.EditRecords));
        _exit = Command("Kayıttan çıkar", () => WithSelected<AnimalRow>(_grid, a => Open(new AnimalExitDialog(_exits, _farms, a))), visible: user.Can(Permission.ExitAnimals));
        Command("Kalıcı sil", Delete, ButtonKind.Danger, user.Can(Permission.DeleteAnimals));
        Command("Aşı karnesi", () => WithSelected<AnimalRow>(_grid, a => Print(() => reports.VaccinationCard(a.Id))));
        ExcelCommand(_grid);

        var filters = Bar();
        _search = Search("Küpe, ad, mikroçip ya da son 4 hane ara", 280, filters);
        _kind = Filter(Choices.OfEnum<AnimalKind>("Tümü"), 120, "Tür", filters);
        _farm = Filter(Choices.OfLookup(_farms.Lookup(), "Tümü"), 200, "İşletme", filters);
        _includeInactive = Filter(new CheckEdit { Text = "Kayıttan çıkanları göster" }, bar: filters);

        _grid.Column("Kimlik", nameof(AnimalRow.Identity), 110).AtLeast(nameof(AnimalRow.Identity), 95)
            .Column("Tür", nameof(AnimalRow.Kind), 55)
            .Column("Irk / tür", nameof(AnimalRow.Breed), 90)
            .Column("Cinsiyet", nameof(AnimalRow.Sex), 55)
            .Column("Yaş", nameof(AnimalRow.Age), 75)
            .Column("İşletme / sahip", nameof(AnimalRow.Owner), 120)
            .Column("Üreme / adet", nameof(AnimalRow.Reproduction), 110)
            .Column("Uyarı", nameof(AnimalRow.Warning), 130)
            .Column("Durum", nameof(AnimalRow.Status), 80);
        _grid.RowColor = row => row switch
        {
            AnimalRow { IsActive: false } => Theme.Line,
            AnimalRow { Withdrawal.Length: > 0 } => Theme.ErrorBack,
            AnimalRow { NeedsPetvet: true } => Theme.WarningBack,
            _ => null
        };
        _grid.SelectionChanged += (_, _) => ShowSelected();
        if (canEdit) _grid.RowActivated += (_, _) => Edit();

        _info.Column("Bilgi", nameof(DetailLine.Label), 90).Column("Değer", nameof(DetailLine.Value), 150);
        _history.Date("Tarih", nameof(AnimalEvent.Date), 62).Column("Tür", nameof(AnimalEvent.Type), 58)
            .Column("Açıklama", nameof(AnimalEvent.Description), 150).Column("Veteriner", nameof(AnimalEvent.Veterinarian), 80);
        var tabs = Tabs();
        Tab(tabs, "Künye", _info);
        Tab(tabs, "Geçmiş", _history);
        Tab(tabs, "Koruyucu takvim", _schedule);
        PreventivePage.ScheduleColumns(_schedule, withAnimal: false);
        Body.Controls.Add(Split(_grid, tabs, 350));
        Body.Controls.Add(filters);
    }

    public override void Reload()
    {
        var filter = new AnimalFilter { Search = _search.Text, Kind = _kind.Value, FarmId = _farm.Value, IncludeInactive = _includeInactive.Checked };
        Fetch(() => _service.List(filter), rows =>
        {
            _grid.SetRows(rows);
            if (rows.Count == 0) ShowSelected();
            Idle($"{rows.Count} kayıt");
        });
    }

    private void ShowSelected()
    {
        var row = _grid.Selected<AnimalRow>();
        _edit.Enabled = _exit.Enabled = _preventiveApply.Enabled = _examine.Enabled = _treat.Enabled = row is { IsActive: true };
        _weight.Enabled = row is { IsActive: true, Kind: not AnimalKind.Chicken };
        _deaths.Enabled = row is { IsActive: true, Kind: AnimalKind.Chicken };
        if (row is null)
        {
            _info.SetRows<DetailLine>([]);
            _history.SetRows<AnimalEvent>([]);
            _schedule.SetRows<PreventiveRow>([]);
            return;
        }

        Fetch(() => (_service.GetDetails(row.Id), _preventive.AnimalSchedule(row.Id)), data =>
        {
            var (details, schedule) = data;
            _info.SetRows(details.IsSuccess ? details.Value.Info : []);
            _history.SetRows(details.IsSuccess ? details.Value.History : []);
            _schedule.SetRows(schedule);
        });
    }

    private void ApplyPreventive() => WithSelected<AnimalRow>(_grid, row =>
    {
        var options = _preventive.GetApplyOptions(row.Id);
        if (options.IsSuccess) Open(new PreventiveApplyDialog(_preventive, row.Id, options.Value, _schedule.Selected<PreventiveRow>()?.ProcedureId, _currentVeterinarianId));
        else Dialogs.Error(FindForm(), options.Message);
    });

    private void AddAnimal() => Open(new AnimalDialog(_service, _farms, _customers, new AnimalForm { Kind = _kind.Value ?? AnimalKind.Cattle, FarmId = _farm.Value }));

    private void Edit() => WithSelected<AnimalRow>(_grid, row =>
    {
        if (!row.IsActive) return;
        var form = _service.GetForm(row.Id);
        if (form.IsSuccess) Open(new AnimalDialog(_service, _farms, _customers, form.Value));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void Delete() => WithSelected<AnimalRow>(_grid, row =>
        Execute(() => _exits.Delete(row.Id), $"{row.Identity} kalıcı olarak silinecek; bu işlem geri alınamaz. Emin misiniz?"));
}
