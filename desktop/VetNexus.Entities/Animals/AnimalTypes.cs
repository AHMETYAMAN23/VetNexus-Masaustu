namespace VetNexus.Entities;

/// <summary>Sığır.</summary>
public class Cattle : Animal
{
    /// <summary>Laktasyonu bilinmeyen dişi bu yaştan sonra (24 ay) süt veriyor sayılır.</summary>
    public const int CalvingAgeDays = 730;

    public Cattle() => Kind = AnimalKind.Cattle;

    public CattleUse Use { get; set; }
    public int LactationNo { get; set; }
    public bool IsDairy => Sex == Sex.Female;

    public override bool GivesMilk(DateOnly today) =>
        Sex == Sex.Female && Use != CattleUse.Beef && ReproductiveStatus != ReproductiveStatus.Dry
        && (LactationNo > 0 || AgeInDays(today) >= CalvingAgeDays);

    public MilkStatus? GetMilkStatus(DateOnly today) =>
        Sex != Sex.Female || Use == CattleUse.Beef ? null
        : ReproductiveStatus == ReproductiveStatus.Dry ? MilkStatus.Dry
        : GivesMilk(today) ? MilkStatus.Lactating
        : MilkStatus.Heifer;

    /// <summary>Kuruya ayrılamıyorsa nedeni, ayrılabiliyorsa null.</summary>
    public string? DryOffObstacle(DateOnly today) => GetMilkStatus(today) switch
    {
        null => "Yalnız süt veren dişi sığır kuruya ayrılabilir.",
        MilkStatus.Dry => "Hayvan zaten kuruda.",
        MilkStatus.Heifer => "Düve henüz laktasyonda değil; kuruya ayrılmaz.",
        _ => ReproductiveStatus != ReproductiveStatus.Pregnant ? "Yalnız gebe inek kuruya ayrılabilir." : null
    };

    public override bool Matches(PreventiveProcedure procedure, DateOnly today) =>
        base.Matches(procedure, today) && (procedure.DairyCondition is null || procedure.DairyCondition == IsDairy);
}

/// <summary>Koyun ya da keçi; hangisi olduğu <see cref="RegisteredAnimal.Kind"/> alanındadır.</summary>
public class SmallRuminant : Animal
{
    public SmallRuminant() => Kind = AnimalKind.Sheep;

    public override bool GivesMilk(DateOnly today) =>
        Sex == Sex.Female && ReproductiveStatus != ReproductiveStatus.Dry && AgeInDays(today) >= 365;
}

public class Horse : Animal
{
    public Horse() => Kind = AnimalKind.Horse;
    public HorseUse Use { get; set; }
}

/// <summary>Kedi ya da köpek; hangisi olduğu <see cref="RegisteredAnimal.Kind"/> alanındadır.</summary>
public class Pet : Animal
{
    public Pet() => Kind = AnimalKind.Cat;

    public string? OfficialRegistryNo { get; set; }
    public bool IsNeutered { get; set; }
    public DateOnly? NeuteredOn { get; set; }
    public LivingArea LivingArea { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? BehaviourNote { get; set; }
    public string? Diet { get; set; }
    public string? PhotoPath { get; set; }
    public bool IsPetvetRegistered { get; set; }
    public DateOnly? PetvetRegisteredOn { get; set; }

    public bool IsSenior(DateOnly today, BreedSize? size) =>
        AgeInDays(today) / 365.25 >= (size is BreedSize.Large or BreedSize.Giant ? 6 : 7);

    public override bool Matches(PreventiveProcedure procedure, DateOnly today) =>
        base.Matches(procedure, today)
        && (procedure.NeuteredCondition is null || procedure.NeuteredCondition == IsNeutered)
        && (procedure.LivingAreaCondition is null || procedure.LivingAreaCondition == LivingArea);
}

/// <summary>Kuş, sürüngen ya da küçük memeli.</summary>
public class ExoticAnimal : Animal
{
    public ExoticAnimal() => Kind = AnimalKind.Exotic;

    public Guid SpeciesId { get; set; }
    public ExoticSpecies Species { get; set; } = null!;
    public ExoticClass Class { get; set; }
    public string? RingNo { get; set; }
    public bool IsBirthDateEstimated { get; set; }
    public string? CitesDocumentNo { get; set; }
    public bool IsForFood { get; set; }
    public bool IsPetvetRegistered { get; set; }
    public DateOnly? PetvetRegisteredOn { get; set; }

    public override bool IsFoodAnimal => IsForFood;

    public override bool Matches(PreventiveProcedure procedure, DateOnly today) =>
        (procedure.ExoticClassCondition is null || procedure.ExoticClassCondition == Class)
        && (procedure.ExoticSpeciesConditionId is null || procedure.ExoticSpeciesConditionId == SpeciesId)
        && (procedure.SexCondition is null || procedure.SexCondition == Sex);
}

/// <summary>Kanatlı partisi: sürü halinde izlenir, tek tek kaydı yoktur.</summary>
public class PoultryFlock : RegisteredAnimal
{
    public PoultryFlock() => Kind = AnimalKind.Chicken;

    public string BatchNo { get; set; } = "";
    public int InitialCount { get; set; }
    public int CurrentCount { get; set; }
    public DateOnly EnteredOn { get; set; }
    public int EntryAgeDays { get; set; }
    public string House { get; set; } = "";
    public PoultryPurpose Purpose { get; set; }

    public override int HeadCount => CurrentCount;
    public decimal MortalityPercent => InitialCount == 0 ? 0 : (decimal)(InitialCount - CurrentCount) / InitialCount * 100;

    public override int AgeInDays(DateOnly today) => EntryAgeDays + (today.DayNumber - EnteredOn.DayNumber);
    public override bool Matches(PreventiveProcedure procedure, DateOnly today) => procedure.TargetKind == AnimalKind.Chicken;
    protected override string BuildIdentity() => BatchNo;
}
