namespace VetNexus.Business.Reproduction;

/// <summary>Üreme servislerinin ortak sorguları ve ortak hayvan denetimi.</summary>
internal static class ReproductionData
{
    public static readonly AnimalKind[] InseminableKinds = [AnimalKind.Cattle, AnimalKind.Sheep, AnimalKind.Goat, AnimalKind.Horse];

    public static List<ReproductionRecord> RecordsOf(this IUnitOfWork uow, Guid animalId) => uow.Query<ReproductionRecord>().Where(r => r.AnimalId == animalId).ToList();

    public static ReproductionParameter? ParametersOf(this IUnitOfWork uow, AnimalKind kind) => uow.Query<ReproductionParameter>().FirstOrDefault(p => p.Kind == kind);

    public static InseminationSettings InseminationSettings(this IUnitOfWork uow) => uow.Query<InseminationSettings>().FirstOrDefault() ?? new InseminationSettings();

    /// <summary>Üreme kaydı yapılamıyorsa nedeni.</summary>
    public static string? BreedingObstacle(this RegisteredAnimal? animal) => animal switch
    {
        null or { IsDeleted: true } => "Hayvan seçilmelidir.",
        not Animal => "Kanatlı partisine üreme kaydı yapılamaz.",
        Animal { Sex: not Sex.Female } => "Üreme kaydı yalnız dişi hayvana yapılır.",
        Pet { IsNeutered: true } => "Kısırlaştırılmış hayvana üreme kaydı yapılamaz.",
        _ => null
    };
}
