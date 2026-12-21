namespace VetNexus.Entities;

public class Breed : BaseEntity
{
    public AnimalKind Kind { get; set; }
    public string Name { get; set; } = "";
    public BreedSize? Size { get; set; }
    public string? CautionNote { get; set; }
    public bool IsLocalBreed { get; set; }
}

public class WeightMeasurement : BaseEntity
{
    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public DateOnly Date { get; set; }
    public decimal Kilograms { get; set; }
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
}

public class PoultryDeath : BaseEntity
{
    public Guid FlockId { get; set; }
    public PoultryFlock Flock { get; set; } = null!;
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}

public class MilkMeasurement : BaseEntity
{
    public const decimal MaxLitres = 80m;

    public Guid AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public DateOnly Date { get; set; }
    /// <summary>Boşsa günlük toplam ölçümüdür.</summary>
    public MilkingSession? Session { get; set; }
    public decimal Litres { get; set; }
}
