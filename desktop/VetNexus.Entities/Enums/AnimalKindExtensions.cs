namespace VetNexus.Entities;

public static class AnimalKindExtensions
{
    public static AnimalGroup Group(this AnimalKind kind) => kind switch
    {
        AnimalKind.Cattle => AnimalGroup.Cattle,
        AnimalKind.Sheep or AnimalKind.Goat => AnimalGroup.SmallRuminant,
        AnimalKind.Chicken => AnimalGroup.Poultry,
        AnimalKind.Horse => AnimalGroup.Horse,
        AnimalKind.Exotic => AnimalGroup.Exotic,
        _ => AnimalGroup.Pet
    };

    /// <summary>Küpe numarasıyla izlenen türler.</summary>
    public static bool HasEarTag(this AnimalKind kind) => kind is AnimalKind.Cattle or AnimalKind.Sheep or AnimalKind.Goat;

    public static bool IsPet(this AnimalKind kind) => kind is AnimalKind.Cat or AnimalKind.Dog;

    /// <summary>Doğrudan müşteriye bağlı türler; diğerleri işletmeye bağlıdır.</summary>
    public static bool HasOwner(this AnimalKind kind) => kind.IsPet() || kind == AnimalKind.Exotic;
}
