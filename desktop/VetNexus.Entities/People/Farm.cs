namespace VetNexus.Entities;

/// <summary>Müşteriye ait çiftlik ya da işletme.</summary>
public class Farm : BaseEntity, ISoftDelete
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Name { get; set; } = "";
    public FarmType Type { get; set; }
    public string? FarmNo { get; set; }
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
    public string Village { get; set; } = "";
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public Guid? ResponsibleVeterinarianId { get; set; }
    public Veterinarian? ResponsibleVeterinarian { get; set; }

    public List<RegisteredAnimal> Animals { get; set; } = [];
}
