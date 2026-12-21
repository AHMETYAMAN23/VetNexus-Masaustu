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
}
