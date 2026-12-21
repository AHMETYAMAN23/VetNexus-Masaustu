namespace VetNexus.Business.Animals;

public sealed record AnimalFilter
{
    public string? Search { get; init; }
    public AnimalKind? Kind { get; init; }
    public Guid? FarmId { get; init; }

    /// <summary>Müşterinin kendi hayvanları ve işletmelerindeki hayvanlar.</summary>
    public Guid? CustomerId { get; init; }
    public bool IncludeInactive { get; init; }
}

public sealed record AnimalRow(
    Guid Id, string Identity, AnimalKind Kind, string? Breed, Sex? Sex, int AgeDays, Guid? FarmId, string Owner,
    ReproductiveStatus? ReproductiveStatus, MilkStatus? MilkStatus, bool? IsNeutered, bool NeedsPetvet, int HeadCount,
    ExitReason? ExitReason, DateOnly? ExitedOn, bool IsActive, string Withdrawal)
{
    public string Age => AgeDays.ToAgeText();
    public string Reproduction => string.Join(" · ", new[]
    {
        ReproductiveStatus?.Text(), MilkStatus?.Text(), IsNeutered == true ? "Kısır" : null, HeadCount != 1 ? $"{HeadCount:N0} adet" : null
    }.OfType<string>());
    public string Warning => string.Join(" · ", new[] { Withdrawal, NeedsPetvet ? "PETVET kaydı yok" : "" }.Where(w => w.Length > 0));
    public string Status => IsActive ? "Aktif" : $"{ExitReason?.Text() ?? "Pasif"} {ExitedOn:dd.MM.yyyy}".Trim();
}

/// <summary>Bütün türler için tek form; türe göre yalnız ilgili alanlar kullanılır.</summary>
public sealed record AnimalForm
{
    public Guid? Id { get; init; }
    public AnimalKind Kind { get; init; } = AnimalKind.Cattle;
    public Guid? FarmId { get; init; }
    public Guid? OwnerCustomerId { get; init; }
    public Guid? BreedId { get; init; }

    public string? EarTag { get; init; }
    public string? Name { get; init; }
    public string? MicrochipNo { get; init; }
    public Sex Sex { get; init; } = Sex.Female;
    public DateOnly? BirthDate { get; init; }
    public string? Color { get; init; }
    public string? MotherEarTag { get; init; }
    public CattleUse CattleUse { get; init; } = CattleUse.Combined;
    public HorseUse HorseUse { get; init; } = HorseUse.Riding;

    public bool IsNeutered { get; init; }
    public DateOnly? NeuteredOn { get; init; }
    public LivingArea LivingArea { get; init; }
    public string? Allergies { get; init; }
    public string? BehaviourNote { get; init; }
    public bool IsPetvetRegistered { get; init; }
    public DateOnly? PetvetRegisteredOn { get; init; }

    public Guid? SpeciesId { get; init; }
    public string? RingNo { get; init; }
    public string? CitesDocumentNo { get; init; }
    public bool IsForFood { get; init; }

    /// <summary>Doğum tarihi bilinmiyor; tahmini yaştan hesaplanır (yalnız egzotik).</summary>
    public bool IsBirthDateEstimated { get; init; }
    public int EstimatedYears { get; init; }
    public int EstimatedMonths { get; init; }

    public string? BatchNo { get; init; }
    public PoultryPurpose Purpose { get; init; }
    public DateOnly? EnteredOn { get; init; }
    public int InitialCount { get; init; } = 100;
    public int EntryAgeDays { get; init; } = 1;
    public string? House { get; init; }

    public byte[]? RowVersion { get; init; }
}

public sealed record DetailLine(string Label, string Value);

/// <summary>Hayvanın geçmişindeki tek olay (muayene, aşı, ölçüm ...).</summary>
public sealed record AnimalEvent(DateTime Date, string Type, string Description, string? Veterinarian);

public sealed record AnimalDetails(IReadOnlyList<DetailLine> Info, IReadOnlyList<AnimalEvent> History);
