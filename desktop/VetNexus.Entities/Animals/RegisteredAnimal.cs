namespace VetNexus.Entities;

/// <summary>
/// Kayıtlı canlı: tek hayvan ya da kanatlı partisi. Bütün türler tek tabloda (TPH) tutulur; klinik kayıtlar
/// türden bağımsız olarak bu tabloya bağlanır.
/// </summary>
public abstract class RegisteredAnimal : BaseEntity, ISoftDelete
{
    public AnimalKind Kind { get; set; }
    public Guid? FarmId { get; set; }
    public Farm? Farm { get; set; }
    public Guid? OwnerCustomerId { get; set; }
    public Customer? OwnerCustomer { get; set; }
    public Guid? BreedId { get; set; }
    public Breed? Breed { get; set; }
    public DateOnly RegisteredOn { get; set; }
    public DateOnly? ExitedOn { get; set; }
    public ExitReason? ExitReason { get; set; }

    /// <summary>Küpe no, ad ya da parti no. Sorgulanabilsin diye sütunda da saklanır.</summary>
    public string Identity { get => BuildIdentity(); protected set { } }

    protected abstract string BuildIdentity();
    public abstract int AgeInDays(DateOnly today);

    /// <summary>Yaş ve cinsiyet gibi koşullara göre koruyucu işlem bu canlıya uygun mu?</summary>
    public abstract bool Matches(PreventiveProcedure procedure, DateOnly today);

    public virtual bool GivesMilk(DateOnly today) => false;

    /// <summary>Gıda değeri olan türlerde arınma süresi izlenir.</summary>
    public virtual bool IsFoodAnimal =>
        Kind is AnimalKind.Cattle or AnimalKind.Sheep or AnimalKind.Goat or AnimalKind.Chicken;

    /// <summary>Toplam uygulama adedi: tek hayvanda 1, kanatlı partisinde mevcut adet.</summary>
    public virtual int HeadCount => 1;
}

/// <summary>Tek tek izlenen hayvan.</summary>
public abstract class Animal : RegisteredAnimal
{
    public Sex Sex { get; set; }
    public DateOnly BirthDate { get; set; }
    public string? EarTag { get; set; }
    public string? Name { get; set; }
    public string? MicrochipNo { get; set; }
    public string? PassportNo { get; set; }
    public string? Color { get; set; }
    public Guid? MotherId { get; set; }
    public Animal? Mother { get; set; }
    public string? MotherEarTag { get; set; }
    public Guid? SireBullId { get; set; }
    public Bull? SireBull { get; set; }
    public ReproductiveStatus ReproductiveStatus { get; set; }
    public DateOnly? ExpectedBirthDate { get; set; }
    public string? DeathCause { get; set; }
    public Guid? TransferFarmId { get; set; }
    public Farm? TransferFarm { get; set; }

    public override int AgeInDays(DateOnly today) => today.DayNumber - BirthDate.DayNumber;

    public bool IsPregnant => ReproductiveStatus is ReproductiveStatus.Pregnant or ReproductiveStatus.Dry;

    public bool HasActiveCycle =>
        ReproductiveStatus is ReproductiveStatus.Inseminated or ReproductiveStatus.Pregnant or ReproductiveStatus.Dry;

    public override bool Matches(PreventiveProcedure procedure, DateOnly today)
    {
        var age = AgeInDays(today);
        return (procedure.SexCondition is null || procedure.SexCondition == Sex)
            && (procedure.MinAgeDays is null || age >= procedure.MinAgeDays)
            && (procedure.MaxAgeDays is null || age <= procedure.MaxAgeDays);
    }

    protected override string BuildIdentity() =>
        !string.IsNullOrWhiteSpace(EarTag) ? EarTag
        : !string.IsNullOrWhiteSpace(Name) ? Name
        : $"Küpesiz {Kind.Text().ToLower(new System.Globalization.CultureInfo("tr-TR"))} ({BirthDate:dd.MM.yyyy} doğumlu)";
}
