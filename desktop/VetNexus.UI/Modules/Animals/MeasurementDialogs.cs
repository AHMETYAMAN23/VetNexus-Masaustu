using VetNexus.Business.Animals;
using VetNexus.Business.People;

namespace VetNexus.UI.Modules.Animals;

public sealed class WeightDialog : EditDialog
{
    private readonly IAnimalMeasurementService _service;
    private readonly Guid _animalId;
    private readonly DateInput _date;
    private readonly NumberInput _kilograms;
    private readonly Choice<Guid?> _veterinarian;

    public WeightDialog(IAnimalMeasurementService service, IVeterinarianService veterinarians, AnimalRow animal, Guid? currentVeterinarianId)
        : base($"Kilo ölçümü: {animal.Identity}", columns: 1)
    {
        _service = service;
        _animalId = animal.Id;
        _date = Add("Date", "Tarih", new DateInput(), true);
        _kilograms = Add("Kilograms", "Kilo (kg)", new NumberInput(0, 0, 2000, 3), true);
        _veterinarian = Add("VeterinarianId", "Veteriner", Choices.OfLookup(veterinarians.Lookup(), "Seçin"), true);
        _veterinarian.Value = currentVeterinarianId;
    }

    protected override Result Save() => _service.AddWeight(_animalId, _date.Required, _kilograms.Value, _veterinarian.Value);
}

public sealed class FlockDeathDialog : EditDialog
{
    private readonly IAnimalMeasurementService _service;
    private readonly Guid _flockId;
    private readonly DateInput _date;
    private readonly NumberInput _count;

    public FlockDeathDialog(IAnimalMeasurementService service, AnimalRow flock) : base($"Ölüm kaydı: {flock.Identity}", columns: 1)
    {
        _service = service;
        _flockId = flock.Id;
        Note($"Partideki mevcut adet: {flock.HeadCount:N0}");
        _date = Add("Date", "Tarih", new DateInput(), true);
        _count = Add("Count", "Ölen adet", new NumberInput(1, 0, 1_000_000), true);
    }

    protected override Result Save() => _service.RecordDeaths(_flockId, _date.Required, _count.Integer);
}
