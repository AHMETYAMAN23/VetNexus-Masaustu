using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

/// <summary>Küpe aralığıyla toplu hayvan ekleme; numaralar kaydetmeden önce önizlenebilir.</summary>
public sealed class AnimalSeriesDialog : EditDialog
{
    private readonly IAnimalSeriesService _service;
    private readonly Choice<Guid?> _farm, _breed;
    private readonly Choice<AnimalKind?> _kind;
    private readonly Choice<Sex?> _sex;
    private readonly Choice<CattleUse?> _use;
    private readonly TextEdit _first, _last;
    private readonly NumberInput _year;
    private readonly Choice<int> _month;
    private readonly DataGrid _preview = new();

    public AnimalSeriesDialog(IAnimalSeriesService service, IAnimalService animals, IFarmService farms, Guid? farmId) : base("Seri ekle")
    {
        _service = service;
        _farm = Add(nameof(AnimalSeriesForm.FarmId), "İşletme", Choices.OfLookup(farms.Lookup(), "Seçin"), true);
        _farm.Value = farmId;
        _kind = Add(nameof(AnimalSeriesForm.Kind), "Tür", Choices.OfEnum(null, AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat), true);
        _first = TextField(nameof(AnimalSeriesForm.FirstEarTag), "İlk küpe no (ör. TR23-0001)", required: true, maxLength: 30);
        _last = TextField(nameof(AnimalSeriesForm.LastEarTag), "Son küpe no (ör. TR23-0020)", required: true, maxLength: 30);
        _breed = Add(nameof(AnimalSeriesForm.BreedId), "Irk", Choices.OfLookup(animals.Breeds(AnimalKind.Cattle), "Belirtilmedi"));
        _sex = Add(nameof(AnimalSeriesForm.Sex), "Cinsiyet", Choices.OfEnum(null, Sex.Female, Sex.Male), true);
        _year = Add(nameof(AnimalSeriesForm.BirthYear), "Doğum yılı", new NumberInput(DateTime.Today.Year, DateTime.Today.Year - 40, DateTime.Today.Year), true);
        _year.Properties.MaskSettings.MaskExpression = "d";
        _month = Add(nameof(AnimalSeriesForm.BirthMonth), "Doğum ayı",
            new Choice<int>().Fill(Enumerable.Range(1, 12).Select(m => (m, Formatting.Turkish.DateTimeFormat.GetMonthName(m)))), true);
        _month.Value = DateTime.Today.Month;
        _use = Add(nameof(AnimalSeriesForm.Use), "Verim yönü", Choices.OfEnum<CattleUse>());
        _use.Value = CattleUse.Combined;
        ButtonRow(Theme.Button("Önizle", onClick: (_, _) => ShowPreview()));
        Host(_preview, 170).Column("Küpe no", nameof(SeriesRow.EarTag)).Column("Durum", nameof(SeriesRow.Status));
        _preview.RowColor = row => row is SeriesRow { IsTaken: true } ? Theme.WarningBack : null;
        _kind.EditValueChanged += (_, _) =>
        {
            _breed.Refill(animals.Breeds(_kind.Value ?? AnimalKind.Cattle), "Belirtilmedi");
            ShowField(_use, _kind.Value == AnimalKind.Cattle);
        };
    }

    private AnimalSeriesForm Read() => new(_farm.Value, _kind.Value ?? AnimalKind.Cattle, _first.Text, _last.Text, _year.Integer, _month.Value,
        _sex.Value ?? Sex.Female, _breed.Value, _use.Value ?? CattleUse.Combined);

    private void ShowPreview()
    {
        var result = _service.Preview(Read());
        _preview.SetRows(result.IsSuccess ? result.Value : []);
        if (!result.IsSuccess) Dialogs.Error(this, string.Join(Environment.NewLine, result.FieldErrors.Values.DefaultIfEmpty(result.Message)));
    }

    protected override Result Save() => _service.Save(Read());
}
