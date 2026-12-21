using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

/// <summary>Egzotik hayvanların uyarıları, bakım koşulları ve türe özel kayıtları.</summary>
public sealed class ExoticPage : ModulePage
{
    private readonly IExoticService _service;
    private readonly IVeterinarianService _veterinarians;
    private readonly Guid? _currentVeterinarianId;
    private readonly DataGrid _animals = new(), _care = new(), _molts = new(), _assessments = new();
    private readonly TrendChart _weights = new("{V:0.#} g");
    private readonly SearchControl _search;
    private readonly CheckEdit _onlyWarnings;
    private readonly SimpleButton[] _records;
    private readonly SimpleButton _molt;
    private readonly bool _canEdit;

    public ExoticPage(IExoticService service, IVeterinarianService veterinarians, ICurrentUser user) : base("Egzotik takip")
    {
        (_service, _veterinarians) = (service, veterinarians);
        _currentVeterinarianId = user.CurrentUser?.VeterinarianId;
        _canEdit = user.Can(Permission.EditRecords);
        _records =
        [
            Command("Bakım koşulu", () => With(a => new CareDialog(_service, a)), ButtonKind.Primary, _canEdit),
            Command("Kilo (gram)", () => With(a => new GramWeightDialog(_service, _veterinarians, a, _currentVeterinarianId)), visible: _canEdit),
            Command("Değerlendirme", () => With(a => new AssessmentDialog(_service, _veterinarians, a, _currentVeterinarianId)), visible: _canEdit),
            Command("Doz hesapla", () => With(a => new DoseDialog(_service, a.Grams, "Tamam")))
        ];
        _molt = Command("Deri değiştirme", () => With(a => new MoltDialog(_service, a)), visible: _canEdit);
        _onlyWarnings = Filter(new CheckEdit { Text = "Yalnız uyarısı olanlar" }, 190);
        _search = Search("Ad, tür ya da sahip…");

        _animals.Column("Hayvan", nameof(ExoticRow.Animal), 100).Column("Tür", nameof(ExoticRow.Species), 120).Column("Sınıf", nameof(ExoticRow.Class), 90)
            .Column("Sahip", nameof(ExoticRow.Owner), 120).Column("Yaş", nameof(ExoticRow.Age), 80).Column("Cinsiyet", nameof(ExoticRow.Sex), 70)
            .Column("Kilo (g)", nameof(ExoticRow.Grams), 60, "0.#", right: true).Column("Uyarı", nameof(ExoticRow.Warning), 330);
        _animals.RowColor = row => row is ExoticRow { Alerts.Count: > 0 } ? Theme.WarningBack : null;
        _animals.SelectionChanged += (_, _) => ShowCard();
        _care.Date("Tarih", nameof(CareRow.Date)).Column("Barınak", nameof(CareRow.Enclosure), 120).Column("Sıcaklık", nameof(CareRow.Temperature), 150)
            .Column("Nem (%)", nameof(CareRow.Humidity), 55, "N0").Column("UVB lamba", nameof(CareRow.Uvb), 150).Date("Sonraki değişim", nameof(CareRow.NextUvbChange))
            .Column("Beslenme", nameof(CareRow.Diet), 160).Column("Zemin", nameof(CareRow.Substrate), 100);
        _molts.Date("Tarih", nameof(MoltRecord.Date)).Column("Sonuç", nameof(MoltRecord.Result), 80).Column("Not", nameof(MoltRecord.Note), 300);
        _assessments.Date("Tarih", nameof(AssessmentRow.Date)).Column("Uygun", nameof(AssessmentRow.Passed), 220).Column("Uygun değil", nameof(AssessmentRow.Failed), 180)
            .Column("Tüy, gaga, tırnak, diş", nameof(AssessmentRow.Conditions), 200).Column("Not", nameof(AssessmentRow.Note), 120).Column("Veteriner", nameof(AssessmentRow.Veterinarian), 100);

        var tabs = Tabs();
        Tab(tabs, "Bakım koşulları", _care, DeleteBar<CareRow>(_care, ExoticRecordKind.Care, r => r.Id));
        Tab(tabs, "Kilo", _weights);
        Tab(tabs, "Deri değiştirme", _molts, DeleteBar<MoltRecord>(_molts, ExoticRecordKind.Molt, r => r.Id));
        Tab(tabs, "Değerlendirmeler", _assessments, DeleteBar<AssessmentRow>(_assessments, ExoticRecordKind.Assessment, r => r.Id));
        Body.Controls.Add(Split(_animals, tabs, 320, below: true));
    }

    private FlowLayoutPanel DeleteBar<T>(DataGrid grid, ExoticRecordKind kind, Func<T, Guid> id) where T : class
    {
        var bar = Bar();
        bar.Visible = _canEdit;
        Command("Kaydı sil", () => WithSelected<T>(grid, r => Execute(() => _service.DeleteRecord(kind, id(r)), "Seçili kayıt silinecek. Emin misiniz?")), ButtonKind.Danger, bar: bar);
        return bar;
    }

    private void With(Func<ExoticRow, EditDialog> dialog) => WithSelected<ExoticRow>(_animals, a => Open(dialog(a)));

    public override void Reload()
    {
        var (search, onlyWarnings) = (_search.Text, _onlyWarnings.Checked);
        Fetch(() => _service.List(search, onlyWarnings), rows =>
        {
            _animals.SetRows(rows);
            foreach (var button in _records) button.Enabled = rows.Count > 0;
            ShowCard();
            Idle($"{rows.Count} egzotik hayvan · {rows.Count(r => r.Alerts.Count > 0)} hayvanda uyarı var");
        });
    }

    private void ShowCard()
    {
        var animal = _animals.Selected<ExoticRow>();
        _molt.Enabled = animal?.Class == ExoticClass.Reptile;
        var card = animal is null ? new ExoticCard([], [], [], []) : _service.Card(animal.Id);
        _care.SetRows(card.Care);
        _molts.SetRows(card.Molts);
        _assessments.SetRows(card.Assessments);
        _weights.SetPoints(animal is null ? "" : $"{animal.Animal}: kilo (gram)", card.Weights);
    }
}
