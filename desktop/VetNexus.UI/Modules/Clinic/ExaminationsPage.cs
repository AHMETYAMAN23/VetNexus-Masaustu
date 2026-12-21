using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using VetNexus.Business.Animals;
using VetNexus.Business.Clinic;
using VetNexus.Business.People;
using VetNexus.Business.Stock;
using VetNexus.Business.Reports;

namespace VetNexus.UI.Modules.Clinic;

/// <summary>Bütün hayvanların muayene ve tedavi kayıtları.</summary>
public sealed class ExaminationsPage : ModulePage
{
    private readonly IExaminationService _examinations;
    private readonly ITreatmentService _treatments;
    private readonly IStockService _stock;
    private readonly IAnimalService _animals;
    private readonly IVeterinarianService _veterinarians;
    private readonly IExoticService _exotics;
    private readonly Guid? _currentVeterinarianId;
    private readonly DataGrid _grid = new(), _info = new(), _treatmentGrid = new();
    private readonly XtraTabControl _tabs = Tabs();
    private readonly SearchControl _search;
    private readonly DateInput _from, _to;
    private readonly Choice<Guid?> _veterinarian;
    private readonly SimpleButton _edit, _treat, _delete, _deleteTreatment;

    public ExaminationsPage(IExaminationService examinations, ITreatmentService treatments, IStockService stock, IAnimalService animals,
        IVeterinarianService veterinarians, IExoticService exotics, IReportService reports, ICurrentUser user) : base("Muayene ve tedavi")
    {
        (_examinations, _treatments, _stock, _animals, _veterinarians, _exotics) = (examinations, treatments, stock, animals, veterinarians, exotics);
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        var canEdit = user.Can(Permission.EditRecords);
        Command("Yeni muayene", () => Open(new ExaminationDialog(_examinations, _animals, _veterinarians,
            new ExaminationForm { Date = DateTime.Now, VeterinarianId = _currentVeterinarianId })), ButtonKind.Primary, canEdit);
        Command("Yeni tedavi", () => OpenTreatment(new TreatmentForm { VeterinarianId = _currentVeterinarianId }), visible: canEdit);

        var filters = Bar();
        _search = Search("Hayvan, sahip, tanı ya da ilaç ara", 240, filters);
        _from = Filter(new DateInput(DateOnly.FromDateTime(DateTime.Today.AddDays(-30))), 115, "Tarih aralığı", filters);
        _to = Filter(new DateInput(), 115, bar: filters);
        _veterinarian = Filter(Choices.OfLookup(veterinarians.Lookup(), "Tümü"), 170, "Veteriner", filters);

        _grid.Time("Tarih", nameof(ExaminationRow.Date)).Column("Hayvan", nameof(ExaminationRow.Animal), 90).Column("İşletme / sahip", nameof(ExaminationRow.Owner), 120)
            .Column("Şikayet", nameof(ExaminationRow.Complaint), 150).Column("Tanı", nameof(ExaminationRow.Diagnosis), 150)
            .Column("Veteriner", nameof(ExaminationRow.Veterinarian), 95);
        _grid.SelectionChanged += (_, _) => ShowSelected();
        if (canEdit) _grid.RowActivated += (_, _) => Edit();
        _info.Column("Bilgi", nameof(DetailLine.Label), 80).Column("Değer", nameof(DetailLine.Value), 180);
        var examinationBar = Bar();
        _edit = Command("Düzenle", Edit, visible: canEdit, bar: examinationBar);
        _treat = Command("Tedavi yaz", () => WithSelected<ExaminationRow>(_grid, e => OpenTreatment(new TreatmentForm
        {
            AnimalId = e.AnimalId, Diagnosis = e.Diagnosis.Length > 200 ? e.Diagnosis[..200] : e.Diagnosis, VeterinarianId = e.VeterinarianId
        })), visible: canEdit, bar: examinationBar);
        _delete = Command("Muayeneyi sil", () => WithSelected<ExaminationRow>(_grid, e => Execute(() => _examinations.Delete(e.Id),
            $"{e.Animal} için {e.Date.ToText()} tarihli muayene silinecek; borcu ters kayıtla kapanır{(e.HasAppointment ? ", randevusu yeniden planlanmış olur" : "")}. "
            + "Bu işlem geri alınamaz. Emin misiniz?")), ButtonKind.Danger, canEdit, examinationBar);
        ExcelCommand(_grid, examinationBar);

        _treatmentGrid.Date("Başlangıç", nameof(TreatmentRow.StartsOn)).Date("Son doz", nameof(TreatmentRow.LastDay)).Column("Hayvan", nameof(TreatmentRow.Animal), 85)
            .Column("İşletme / sahip", nameof(TreatmentRow.Owner), 110).Column("Tanı", nameof(TreatmentRow.Diagnosis), 110).Column("İlaç", nameof(TreatmentRow.Medicine), 130)
            .Column("Lot", nameof(TreatmentRow.LotNo), 65).Column("Doz", nameof(TreatmentRow.Dose), 50).Column("Yol", nameof(TreatmentRow.Route), 65)
            .Column("Süre", nameof(TreatmentRow.Plan), 95).Date("Süt arınma", nameof(TreatmentRow.Milk)).Date("Et arınma", nameof(TreatmentRow.Meat))
            .Date("Yumurta", nameof(TreatmentRow.Egg)).Column("Veteriner", nameof(TreatmentRow.Veterinarian), 85).Column("Not", nameof(TreatmentRow.Note), 80);
        _treatmentGrid.RowColor = row => row is TreatmentRow { IsInWithdrawal: true } ? Theme.WarningBack : null;
        _treatmentGrid.SelectionChanged += (_, _) => ShowSelected();
        var treatmentBar = Bar();
        _deleteTreatment = Command("Tedaviyi sil", () => WithSelected<TreatmentRow>(_treatmentGrid, t => Execute(() => _treatments.Delete(t.Id),
            $"{t.Animal} için {t.Medicine} tedavisi ve arınma kaydı silinecek; ilaç depoya döner, borcu ters kayıtla kapanır. "
            + "İlaç hayvana gerçekten uygulandıysa silmeyin. Emin misiniz?")), ButtonKind.Danger, canEdit, treatmentBar);
        Command("Reçete", () => WithSelected<TreatmentRow>(_treatmentGrid, t => Print(() => reports.Prescription(t.Id))), bar: treatmentBar);
        ExcelCommand(_treatmentGrid, treatmentBar);
        var note = Theme.Label("Sarı satır: arınması süren tedavi.", Theme.SmallFont, Theme.MutedText);
        note.Margin = new Padding(8, 11, 0, 0);
        treatmentBar.Controls.Add(note);

        Tab(_tabs, "Muayeneler", Split(_grid, _info, 360), examinationBar);
        Tab(_tabs, "Tedaviler", _treatmentGrid, treatmentBar);
        Body.Controls.Add(_tabs);
        Body.Controls.Add(filters);
        ShowSelected();
    }

    public override void Reload()
    {
        var (from, to, search, veterinarian) = (_from.Required, _to.Required, _search.Text, _veterinarian.Value);
        Fetch(() => (Examinations: _examinations.List(from, to, search, veterinarian), Treatments: _treatments.List(from, to, search, veterinarian)), data =>
        {
            _grid.SetRows(data.Examinations);
            _treatmentGrid.SetRows(data.Treatments);
            ShowSelected();
            Idle($"{data.Examinations.Count:N0} muayene · {data.Treatments.Count:N0} tedavi");
        });
    }

    private void ShowSelected()
    {
        var row = _grid.Selected<ExaminationRow>();
        _edit.Enabled = _treat.Enabled = _delete.Enabled = row is not null;
        _deleteTreatment.Enabled = _treatmentGrid.Selected<TreatmentRow>() is not null;
        _info.SetRows(row is null ? [] : new DetailLine[]
        {
            new("Hayvan", $"{row.Animal} ({row.Kind.Text()})"), new("Sahip", row.Owner), new("Tarih", row.Date.ToText()), new("Veteriner", row.Veterinarian),
            new("Şikayet", row.Complaint), new("Bulgular", row.Findings), new("Ateş", row.Temperature is { } t ? $"{t.ToAmount()} °C" : ""), new("Tanı", row.Diagnosis),
            new("Plan / not", row.Notes ?? "")
        }.Concat(row.Prescriptions.Select(p => new DetailLine("Reçete", $"{p.Product}, {p.Dose}, {p.Days} gün, {p.Route}"))).Where(l => l.Value.Length > 0));
    }

    private void Edit() => WithSelected<ExaminationRow>(_grid, row =>
    {
        var form = _examinations.GetForm(row.Id);
        if (form.IsSuccess) Open(new ExaminationDialog(_examinations, _animals, _veterinarians, form.Value, row.Animal));
        else Dialogs.Error(FindForm(), form.Message);
    });

    private void OpenTreatment(TreatmentForm form) => Open(new TreatmentDialog(_treatments, _stock, _animals, _veterinarians, _exotics, form));
}
