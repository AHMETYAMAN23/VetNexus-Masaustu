using DevExpress.XtraEditors;
using VetNexus.Business.Settings;

namespace VetNexus.UI.Modules.Settings;

/// <summary>Bir ayar grubunun bütün alanları; alanlar ve sınırları tanımdan üretilir.</summary>
public sealed class SettingGroupDialog : EditDialog
{
    private readonly ISettingsService _service;
    private readonly SettingsForm _form;
    private readonly List<(string Key, Func<decimal> Value)> _values = [];

    public SettingGroupDialog(ISettingsService service, SettingsForm form) : base(form.Group, columns: form.Fields.Count > 8 ? 3 : 2)
    {
        (_service, _form) = (service, form);
        Note(form.Note);
        foreach (var field in form.Fields)
        {
            if (field.IsTime)
            {
                var time = Add(field.Key, field.Label, new TimeInput(TimeOnly.MinValue.AddMinutes((double)field.Value)), true);
                _values.Add((field.Key, () => (decimal)time.Value.ToTimeSpan().TotalMinutes));
                continue;
            }

            var number = Add(field.Key, field.Label, new NumberInput(field.Value, field.Min, field.Max, field.Decimals), true);
            number.ToolTip = $"{field.RangeText} arasında";
            _values.Add((field.Key, () => number.Value));
        }
    }

    protected override Result Save() => _service.Save(_form.Group, _values.ToDictionary(v => v.Key, v => v.Value()), _form.RowVersion);
}

public sealed class BreedDialog : EditDialog
{
    private readonly IDefinitionService _service;
    private readonly BreedForm _form;
    private readonly Choice<AnimalKind?> _kind;
    private readonly Choice<BreedSize?> _size;
    private readonly TextEdit _name;
    private readonly MemoEdit _note;
    private readonly CheckEdit _local;

    public BreedDialog(IDefinitionService service, BreedForm form) : base(form.Id is null ? "Yeni ırk" : $"Irk: {form.Name}")
    {
        (_service, _form) = (service, form);
        _kind = Add(nameof(form.Kind), "Tür", Choices.OfEnum(null, AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Horse, AnimalKind.Cat, AnimalKind.Dog), true);
        _kind.Value = form.Kind;
        _name = TextField(nameof(form.Name), "Irk adı", form.Name, true, 100);
        _size = Add(nameof(form.Size), "Boyut", Choices.OfEnum<BreedSize>("Belirtilmedi"));
        _size.Value = form.Size;
        _local = CheckField(nameof(form.IsLocal), "Yerli ırk", form.IsLocal);
        _note = MemoField(nameof(form.CautionNote), "Dikkat notu (muayene ve operasyonda uyarı olarak görünür)", form.CautionNote);
    }

    protected override Result Save() => _service.SaveBreed(_form with
    {
        Kind = _kind.Value!.Value, Name = _name.Text, Size = _size.Value, IsLocal = _local.Checked, CautionNote = _note.Text
    });
}

public sealed class SpeciesDialog : EditDialog
{
    private readonly IDefinitionService _service;
    private readonly SpeciesForm _form;
    private readonly TextEdit _name;
    private readonly Choice<ExoticClass?> _class;
    private readonly CheckEdit _cites, _petvet, _food;
    private readonly CheckList<ExoticTracking> _tracking;

    public SpeciesDialog(IDefinitionService service, SpeciesForm form) : base(form.Id is null ? "Yeni egzotik tür" : $"Egzotik tür: {form.Name}")
    {
        (_service, _form) = (service, form);
        _name = TextField(nameof(form.Name), "Tür adı", form.Name, true, 100);
        _class = Add(nameof(form.Class), "Sınıf", Choices.OfEnum<ExoticClass>(), true);
        _class.Value = form.Class;
        _cites = CheckField(nameof(form.IsCitesListed), "CITES kapsamında", form.IsCitesListed);
        _petvet = CheckField(nameof(form.RequiresPetvet), "PETVET kaydı gerekir", form.RequiresPetvet);
        _food = CheckField(nameof(form.CanBeFoodAnimal), "Gıda amaçlı olabilir", form.CanBeFoodAnimal);
        Section("İzlenecek bakım konuları");
        _tracking = Host(new CheckList<ExoticTracking>(Enum.GetValues<ExoticTracking>().Where(t => t != ExoticTracking.None).Select(t => (t, t.Text())), t => form.Tracking.HasFlag(t)), 110,
            nameof(form.Tracking));
    }

    protected override Result Save() => _service.SaveSpecies(_form with
    {
        Name = _name.Text, Class = _class.Value!.Value, IsCitesListed = _cites.Checked, RequiresPetvet = _petvet.Checked, CanBeFoodAnimal = _food.Checked,
        Tracking = _tracking.CheckedValues.Aggregate(ExoticTracking.None, (all, t) => all | t)
    });
}

public sealed class FeastDialog : EditDialog
{
    private readonly IDefinitionService _service;
    private readonly DateInput _day;

    public FeastDialog(IDefinitionService service, DateOnly day) : base("Kurban Bayramı tarihi", columns: 1)
    {
        _service = service;
        Note("Tarihi Diyanet takviminden doğrulayın. Aynı yılın eski tarihi varsa değişir.");
        _day = Add(nameof(FeastRow.FirstDay), "Bayramın ilk günü", new DateInput(day), true);
    }

    protected override Result Save() => _service.SaveFeast(_day.Required);
}

/// <summary>Tek metin alanlı küçük pencere: kritik antibiyotik adı, panel adı.</summary>
public sealed class NameDialog : EditDialog
{
    private readonly Func<string, Result> _save;
    private readonly TextEdit _name;

    public NameDialog(string title, string label, int maxLength, Func<string, Result> save) : base(title, columns: 1)
    {
        _save = save;
        _name = TextField("Name", label, required: true, maxLength: maxLength);
    }

    protected override Result Save() => _save(_name.Text);
}

public sealed class ConsentTemplateDialog : EditDialog
{
    private readonly IDefinitionService _service;
    private readonly ConsentTemplateRow _row;
    private readonly MemoEdit _text;

    public ConsentTemplateDialog(IDefinitionService service, ConsentTemplateRow row) : base($"Onam metni: {row.Name}")
    {
        (_service, _row) = (service, row);
        Note("Metin yeni imzalanacak formlarda görünür. İmzalanmış formlar imza anındaki metni saklar.");
        _text = MemoField("Text", "Riskler", row.Text, true, ConsentTemplate.MaxTextLength, 260);
    }

    protected override Result Save() => _service.SaveConsentTemplate(_row.Id, _text.Text, _row.RowVersion);
}

public sealed class LabParameterDialog : EditDialog
{
    private readonly ILabDefinitionService _service;
    private readonly LabParameterForm _form;
    private readonly Choice<Guid?> _panel;
    private readonly TextEdit _code, _name, _unit, _synonyms;
    private readonly NumberInput _decimals;

    public LabParameterDialog(ILabDefinitionService service, LabParameterForm form) : base(form.Id is null ? "Yeni parametre" : $"Parametre: {form.Name}")
    {
        (_service, _form) = (service, form);
        _panel = Add(nameof(form.PanelId), "Panel", Choices.OfLookup(service.Panels()), true);
        _panel.Value = form.PanelId;
        _code = TextField(nameof(form.Code), "Kod", form.Code, true, 20);
        _panel.Enabled = _code.Enabled = form.Id is null;
        _name = TextField(nameof(form.Name), "Ad", form.Name, true, 100);
        _unit = TextField(nameof(form.Unit), "Birim", form.Unit, true, 30);
        _decimals = Add(nameof(form.Decimals), "Ondalık basamak", new NumberInput(form.Decimals, 0, 4, 0), true);
        _synonyms = TextField(nameof(form.Synonyms), "Cihaz dosyasındaki diğer adları (virgülle ayırın)", form.Synonyms, maxLength: 300, wide: true);
    }

    protected override Result Save() => _service.SaveParameter(_form with
    {
        PanelId = _panel.Value, Code = _code.Text, Name = _name.Text, Unit = _unit.Text, Decimals = _decimals.Integer, Synonyms = _synonyms.Text
    });
}

public sealed class LabRangeDialog : EditDialog
{
    private readonly ILabDefinitionService _service;
    private readonly LabRangeForm _form;
    private readonly Choice<AnimalKind?> _kind;
    private readonly Choice<LabAgeGroup?> _age;
    private readonly OptionalNumberInput _low, _high, _criticalLow, _criticalHigh;
    private readonly TextEdit _source;

    public LabRangeDialog(ILabDefinitionService service, LabParameterForm parameter, LabRangeForm form) : base($"Referans aralığı: {parameter.Name} ({parameter.Unit})")
    {
        (_service, _form) = (service, form);
        _kind = Add(nameof(form.Kind), "Tür", Choices.OfEnum<AnimalKind>(), true);
        _kind.Value = form.Kind;
        _age = Add(nameof(form.AgeGroup), "Yaş grubu", Choices.OfEnum<LabAgeGroup>("Bütün yaşlar"));
        _age.Value = form.AgeGroup;
        _low = Add(nameof(form.Low), "Alt sınır", new OptionalNumberInput(form.Low), true);
        _high = Add(nameof(form.High), "Üst sınır", new OptionalNumberInput(form.High), true);
        _criticalLow = Add(nameof(form.CriticalLow), "Kritik alt sınır", new OptionalNumberInput(form.CriticalLow));
        _criticalHigh = Add(nameof(form.CriticalHigh), "Kritik üst sınır", new OptionalNumberInput(form.CriticalHigh));
        _source = TextField(nameof(form.Source), "Kaynak", form.Source, wide: true);
    }

    protected override Result Save() => _service.SaveRange(_form with
    {
        Kind = _kind.Value!.Value, AgeGroup = _age.Value, Low = _low.Number, High = _high.Number, CriticalLow = _criticalLow.Number, CriticalHigh = _criticalHigh.Number, Source = _source.Text
    });
}
