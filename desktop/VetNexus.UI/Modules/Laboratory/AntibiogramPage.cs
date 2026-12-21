using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Laboratory;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Bölgesel direnç tablosu, antibiyogram kayıtları ve işletmelerin akılcı antibiyotik skoru.</summary>
public sealed class AntibiogramPage : ModulePage
{
    private readonly IAntibiogramService _service;
    private readonly DateInput _from, _to;
    private readonly Choice<string?> _district;
    private readonly Choice<AnimalKind?> _kind;
    private readonly ResistanceGrid _table = new();
    private readonly DataGrid _pathogens = new(), _tests = new(), _scores = new(), _reasons = new();
    private readonly SimpleButton _delete;

    public AntibiogramPage(IAntibiogramService service, IAnimalService animals, IVeterinarianService veterinarians, ICurrentUser user) : base("Antibiyogram ve direnç")
    {
        _service = service;
        var canEdit = user.Can(Permission.EditRecords);
        var today = DateOnly.FromDateTime(DateTime.Today);
        Command("Yeni antibiyogram", () => Open(new AntibiogramDialog(_service, animals, veterinarians, user.CurrentUser?.VeterinarianId)), ButtonKind.Primary, canEdit);
        _from = Filter(new DateInput(today.AddMonths(-ResistanceRules.TableMonths)), 115, "Başlangıç");
        _to = Filter(new DateInput(today), 115, "Bitiş");
        _district = Filter(new Choice<string?>(), 150, "İlçe");
        _kind = Filter(Choices.OfEnum<AnimalKind>("Hepsi"), 120, "Tür");

        _pathogens.Column("Etken", nameof(PathogenSummary.Pathogen), 150).Column("İzolat", nameof(PathogenSummary.Isolates), 50, "N0")
            .Column("Duyarlılığı en yüksek antibiyotikler", nameof(PathogenSummary.MostEffective), 420);
        var legend = Theme.Label(ResistanceGrid.Legend, Theme.SmallFont, Theme.MutedText);
        legend.Dock = DockStyle.Bottom;
        legend.Padding = new Padding(2, 6, 2, 6);

        _tests.Date("Tarih", nameof(AntibiogramRow.Date)).Column("Hayvan", nameof(AntibiogramRow.Animal), 110).Column("İşletme / sahip", nameof(AntibiogramRow.Owner), 130)
            .Column("İlçe", nameof(AntibiogramRow.District), 80).Column("Numune", nameof(AntibiogramRow.SampleType), 60).Column("Etken", nameof(AntibiogramRow.Pathogen), 130)
            .Column("Dirençli", nameof(AntibiogramRow.Resistant), 160).Column("Orta", nameof(AntibiogramRow.Intermediate), 100).Column("Duyarlı", nameof(AntibiogramRow.Susceptible), 200)
            .Column("Veteriner", nameof(AntibiogramRow.Veterinarian), 110);
        var testBar = Bar();
        _delete = Command("Sil", () => WithSelected<AntibiogramRow>(_tests, t => Execute(() => _service.Delete(t.Id), $"{t.Animal}: {t.Date.ToText()} tarihli antibiyogram silinecek. Emin misiniz?")),
            ButtonKind.Danger, canEdit, testBar);
        ExcelCommand(_tests, testBar);

        _scores.Column("Skor", nameof(FarmScoreRow.Grade), 45).Column("İşletme", nameof(FarmScoreRow.Farm), 160).Column("İlçe", nameof(FarmScoreRow.District), 80)
            .Column("Hayvan", nameof(FarmScoreRow.Animals), 55, "N0").Column("Antibiyotik tedavisi", nameof(FarmScoreRow.Treatments), 75, "N0")
            .Column("100 hayvanda ayda", nameof(FarmScoreRow.MonthlyPer100), 75, "0.#", right: true).Column("Kritik antibiyotik (%)", nameof(FarmScoreRow.CriticalPercent), 75, "N0")
            .Column("Antibiyogramsız (%)", nameof(FarmScoreRow.UntestedPercent), 85, "N0");
        _scores.RowColor = row => row is FarmScoreRow { Grade: "D" or "E" } ? Theme.ErrorBack : row is FarmScoreRow { Grade: "C" } ? Theme.WarningBack : null;
        _scores.SelectionChanged += (_, _) => _reasons.SetRows((_scores.Selected<FarmScoreRow>()?.Score.Reasons ?? []).Select(r => new LookupItem(Guid.Empty, r)));
        _reasons.Column("Skorun gerekçesi", nameof(LookupItem.Text));

        var tabs = Tabs();
        Tab(tabs, "Direnç tablosu", Split(_table, _pathogens, 200, below: true), legend);
        Tab(tabs, "Antibiyogramlar", _tests, testBar);
        Tab(tabs, "Akılcı antibiyotik skoru", Split(_scores, _reasons, 170, below: true));
        Body.Controls.Add(tabs);
    }

    public override void Reload()
    {
        var filter = new AntibiogramFilter(_from.Required, _to.Required, _district.Value, Kind: _kind.Value);
        Fetch(() => (Districts: _service.Districts(), Table: _service.Table(filter), Scores: _service.Scores()), data =>
        {
            if (_district.Properties.DataSource is null) _district.Fill(data.Districts.Select(d => ((string?)d, d)), "Bütün ilçeler");
            _table.SetTable(data.Table);
            _pathogens.SetRows(data.Table.Pathogens);
            _tests.SetRows(data.Table.Tests);
            _scores.SetRows(data.Scores);
            _delete.Enabled = data.Table.Tests.Count > 0;
            Idle($"{data.Table.Tests.Count} antibiyogram · {data.Table.Pathogens.Count} etken · {data.Scores.Count(s => s.Grade is "D" or "E")} işletmenin antibiyotik skoru D ya da E");
        });
    }
}
