using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

public sealed class CareDialog : EditDialog
{
    private readonly IExoticService _service;
    private readonly Guid _animalId;
    private readonly DateInput _date, _uvbChanged;
    private readonly TextEdit _enclosure, _substrate;
    private readonly OptionalNumberInput _hot, _cool, _humidity;
    private readonly CheckEdit _uvb;
    private readonly MemoEdit _diet;

    public CareDialog(IExoticService service, ExoticRow animal) : base($"Bakım koşulları: {animal.Animal}")
    {
        (_service, _animalId) = (service, animal.Id);
        _date = Add(nameof(CareForm.Date), "Tarih", new DateInput(), true);
        _enclosure = TextField(nameof(CareForm.EnclosureSize), "Barınak boyutu", maxLength: 100);
        _hot = Add(nameof(CareForm.HotZone), "Sıcak bölge (°C)", new OptionalNumberInput());
        _cool = Add(nameof(CareForm.CoolZone), "Serin bölge (°C)", new OptionalNumberInput());
        _humidity = Add(nameof(CareForm.Humidity), "Nem (%)", new OptionalNumberInput());
        _substrate = TextField(nameof(CareForm.Substrate), "Zemin / altlık", maxLength: 100);
        _uvb = CheckField(nameof(CareForm.HasUvbLamp), "UVB lamba var");
        _uvbChanged = Add(nameof(CareForm.UvbChangedOn), "Son lamba değişimi", new DateInput(optional: true));
        _diet = MemoField(nameof(CareForm.Diet), "Beslenme", maxLength: 300, height: 55);
        _uvb.CheckedChanged += (_, _) => ShowField(_uvbChanged, _uvb.Checked);
        ShowField(_uvbChanged, false);
    }

    protected override Result Save() => _service.SaveCare(new CareForm
    {
        AnimalId = _animalId, Date = _date.Required, EnclosureSize = _enclosure.Text, HotZone = _hot.Number, CoolZone = _cool.Number, Humidity = _humidity.Integer, Substrate = _substrate.Text,
        HasUvbLamp = _uvb.Checked, UvbChangedOn = _uvbChanged.Date, Diet = _diet.Text
    });
}

public sealed class GramWeightDialog : EditDialog
{
    private const decimal MaxGrams = 200_000;

    private readonly IExoticService _service;
    private readonly Guid _animalId;
    private readonly DateInput _date;
    private readonly NumberInput _grams;
    private readonly Choice<Guid?> _veterinarian;

    public GramWeightDialog(IExoticService service, IVeterinarianService veterinarians, ExoticRow animal, Guid? veterinarianId) : base($"Kilo ölçümü: {animal.Animal}", columns: 1)
    {
        (_service, _animalId) = (service, animal.Id);
        if (animal.Grams is { } last) Note($"Son ölçüm: {last.ToAmount()} g", Theme.Surface);
        _date = Add("Date", "Tarih", new DateInput(), true);
        _grams = Add("Kilograms", "Kilo (gram)", new NumberInput(0, 0, MaxGrams, 1), true);
        _veterinarian = Add("VeterinarianId", "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
    }

    protected override Result Save() => _service.AddWeight(_animalId, _date.Required, _grams.Value, _veterinarian.Value);
}

public sealed class MoltDialog : EditDialog
{
    private readonly IExoticService _service;
    private readonly Guid _animalId;
    private readonly DateInput _date;
    private readonly Choice<MoltResult?> _result;
    private readonly MemoEdit _note;

    public MoltDialog(IExoticService service, ExoticRow animal) : base($"Deri değiştirme: {animal.Animal}", columns: 1)
    {
        (_service, _animalId) = (service, animal.Id);
        _date = Add(nameof(MoltForm.Date), "Tarih", new DateInput(), true);
        _result = Add(nameof(MoltForm.Result), "Sonuç", Choices.OfEnum<MoltResult>(), true);
        _result.Value = MoltResult.Complete;
        _note = MemoField(nameof(MoltForm.Note), "Not (ör. kalıntı yeri)", maxLength: 300);
    }

    protected override Result Save() => _service.AddMolt(new MoltForm(_animalId, _date.Required, _result.Value ?? MoltResult.Complete, _note.Text));
}

/// <summary>Kontrol listesi: her madde uygun, uygun değil ya da bakılmadı.</summary>
public sealed class AssessmentDialog : EditDialog
{
    private readonly IExoticService _service;
    private readonly Guid _animalId;
    private readonly DateInput _date;
    private readonly Choice<Guid?> _veterinarian;
    private readonly List<(string Item, Choice<bool?> Passed)> _items = [];
    private readonly TextEdit _feather, _beak, _nail, _dental;
    private readonly MemoEdit _note;

    public AssessmentDialog(IExoticService service, IVeterinarianService veterinarians, ExoticRow animal, Guid? veterinarianId) : base($"Bakım değerlendirmesi: {animal.Animal}")
    {
        (_service, _animalId) = (service, animal.Id);
        _date = Add(nameof(AssessmentForm.Date), "Tarih", new DateInput(), true);
        _veterinarian = Add(nameof(AssessmentForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        Section("Kontrol listesi");
        foreach (var item in ExoticRules.CheckList(animal.Class)) _items.Add((item, Add("", item, new Choice<bool?>().Fill([(true, "Uygun"), (false, "Uygun değil")], "Bakılmadı"))));
        var (hasFeather, hasDental) = (animal.Tracking.HasFlag(ExoticTracking.FeatherBeakNail), animal.Tracking.HasFlag(ExoticTracking.DentalCheck));
        _feather = TextField(nameof(AssessmentForm.Feather), "Tüy durumu");
        _beak = TextField(nameof(AssessmentForm.Beak), "Gaga durumu");
        _nail = TextField(nameof(AssessmentForm.Nail), "Tırnak durumu");
        _dental = TextField(nameof(AssessmentForm.Dental), "Diş durumu");
        foreach (var field in new[] { _feather, _beak, _nail }) ShowField(field, hasFeather);
        ShowField(_dental, hasDental);
        _note = MemoField(nameof(AssessmentForm.Note), "Not", height: 50);
    }

    protected override Result Save() => _service.SaveAssessment(new AssessmentForm
    {
        AnimalId = _animalId, VeterinarianId = _veterinarian.Value, Date = _date.Required, Passed = _items.Where(i => i.Passed.Value == true).Select(i => i.Item).ToList(),
        Failed = _items.Where(i => i.Passed.Value == false).Select(i => i.Item).ToList(), Feather = _feather.Text, Beak = _beak.Text, Nail = _nail.Text, Dental = _dental.Text, Note = _note.Text
    });
}

/// <summary>Gram ve mg/kg üzerinden verilecek hacmi hesaplar.</summary>
public sealed class DoseDialog : EditDialog
{
    private readonly IExoticService _service;
    private readonly NumberInput _grams, _perKg, _perMl;
    private readonly LabelControl _result;

    /// <param name="service">Egzotik servis.</param>
    /// <param name="grams">Son kilo.</param>
    /// <param name="saveText">Onay düğmesinin metni.</param>
    public DoseDialog(IExoticService service, decimal? grams, string saveText) : base("Doz hesapla", columns: 1, saveText: saveText)
    {
        _service = service;
        _grams = Add("Grams", "Kilo (gram)", new NumberInput(grams ?? 0, 0, 200_000, 1), true);
        _perKg = Add("MilligramsPerKg", "Doz (mg/kg)", new NumberInput(0, 0, 10_000, 3), true);
        _perMl = Add("MilligramsPerMl", "İlacın derişimi (mg/ml)", new NumberInput(0, 0, 10_000, 3), true);
        _result = Note("Üç değeri de girince verilecek hacim burada görünür.", Theme.SuccessBack);
        foreach (var input in new[] { _grams, _perKg, _perMl }) input.EditValueChanged += (_, _) => Calculate();
    }

    /// <summary>Hesaplanan hacim (ml).</summary>
    public decimal Millilitres { get; private set; }

    private Result<DoseResult> Calculate()
    {
        var result = _service.Dose(_grams.Value, _perKg.Value, _perMl.Value);
        if (!result.IsSuccess) return result;
        Millilitres = result.Value.Millilitres;
        _result.Text = $"Verilecek miktar: {result.Value.Milligrams.ToAmount()} mg = {Millilitres.ToAmount()} ml" + (result.Value.NeedsDilution ? $"{Environment.NewLine}Hacim çok küçük: seyreltme gerekebilir." : "");
        _result.Appearance.BackColor = result.Value.NeedsDilution ? Theme.WarningBack : Theme.SuccessBack;
        return result;
    }

    protected override Result Save()
    {
        var result = Calculate();
        return result.IsSuccess ? Result.Ok($"Hesaplanan hacim: {Millilitres.ToAmount()} ml") : result;
    }
}
