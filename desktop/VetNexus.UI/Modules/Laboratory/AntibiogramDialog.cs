using DevExpress.XtraEditors;
using VetNexus.Business.Animals;
using VetNexus.Business.Laboratory;
using VetNexus.Business.People;
using VetNexus.UI.Modules.Clinic;

namespace VetNexus.UI.Modules.Laboratory;

/// <summary>Antibiyogram girişi: panel antibiyotikleri ve listede olmayan bir antibiyotik.</summary>
public sealed class AntibiogramDialog : EditDialog
{
    private readonly IAntibiogramService _service;
    private readonly Choice<Guid?> _animal, _veterinarian;
    private readonly DateInput _date;
    private readonly Choice<SampleType?> _sample;
    private readonly ComboBoxEdit _pathogen = new();
    private readonly List<(string Antibiotic, Choice<SusceptibilityResult?> Result)> _results = [];
    private readonly TextEdit _other;
    private readonly Choice<SusceptibilityResult?> _otherResult;

    public AntibiogramDialog(IAntibiogramService service, IAnimalService animals, IVeterinarianService veterinarians, Guid? veterinarianId) : base("Yeni antibiyogram", columns: 3)
    {
        _service = service;
        _animal = Add(nameof(AntibiogramForm.AnimalId), "Hayvan", new Choice<Guid?>().FillAnimals(animals.List(new AnimalFilter())), true);
        _veterinarian = Add(nameof(AntibiogramForm.VeterinarianId), "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = veterinarianId;
        _date = Add(nameof(AntibiogramForm.Date), "Numune tarihi", new DateInput(), true);
        _sample = Add(nameof(AntibiogramForm.SampleType), "Numune türü", Choices.OfEnum<SampleType>("Seçin"), true);
        _pathogen.Properties.Items.AddRange(AntibioticCatalog.Pathogens.ToArray());
        _pathogen.Properties.MaxLength = 100;
        Add(nameof(AntibiogramForm.Pathogen), "İzole edilen etken (listede yoksa yazın)", _pathogen, true);
        Section("Antibiyotik sonuçları");
        foreach (var antibiotic in AntibioticCatalog.Panel)
            _results.Add((antibiotic, Add("", antibiotic, Choices.OfEnum<SusceptibilityResult>("Test edilmedi"))));
        _other = TextField("Other", "Başka antibiyotik", maxLength: 100);
        _otherResult = Add("OtherResult", "Başka antibiyotiğin sonucu", Choices.OfEnum<SusceptibilityResult>("Test edilmedi"));
    }

    protected override Result Save()
    {
        var results = _results.Where(r => r.Result.Value is not null).Select(r => (r.Antibiotic, r.Result.Value!.Value)).ToList();
        if (_other.Text.Trim().Length > 0 != _otherResult.Value is not null) return Result.Fail("Başka antibiyotiğin adını ve sonucunu birlikte girin.");
        if (_otherResult.Value is { } other) results.Add((_other.Text, other));
        return _service.Save(new AntibiogramForm
        {
            AnimalId = _animal.Value, VeterinarianId = _veterinarian.Value, Date = _date.Required, SampleType = _sample.Value, Pathogen = _pathogen.Text, Results = results
        });
    }
}
