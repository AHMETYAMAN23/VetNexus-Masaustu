namespace VetNexus.Business.Animals;

/// <summary>Aynı işletmeye küpe aralığıyla toplu ekleme; doğum tarihi seçilen ayın birinci günüdür.</summary>
public sealed record AnimalSeriesForm(
    Guid? FarmId, AnimalKind Kind, string FirstEarTag, string LastEarTag, int BirthYear, int BirthMonth, Sex Sex, Guid? BreedId, CattleUse Use);

public sealed record SeriesRow(string EarTag, bool IsTaken)
{
    public string Status => IsTaken ? "Bu numara kayıtlı" : "Eklenebilir";
}

public interface IAnimalSeriesService
{
    Result<IReadOnlyList<SeriesRow>> Preview(AnimalSeriesForm form);

    /// <summary>Numaralardan biri bile kayıtlıysa hiçbir hayvan eklenmez.</summary>
    Result<int> Save(AnimalSeriesForm form);
}

internal sealed class AnimalSeriesService(ServiceContext context) : ServiceBase(context), IAnimalSeriesService
{
    public Result<IReadOnlyList<SeriesRow>> Preview(AnimalSeriesForm form) => Read(uow => Preview(uow, form));

    private Result<IReadOnlyList<SeriesRow>> Preview(IUnitOfWork uow, AnimalSeriesForm form)
    {
        var tags = EarTagRules.Range(form.FirstEarTag, form.LastEarTag);
        var birthDate = BirthDate(form);
        var validator = new Validator()
            .Check(form.Kind.HasEarTag(), nameof(form.Kind), "Seri ekleme yalnız büyükbaş ve küçükbaş için yapılabilir.")
            .Check(form.Sex != Sex.Unknown, nameof(form.Sex), "Cinsiyet seçilmelidir.")
            .Check(uow.Find<Farm>(form.FarmId) is { IsDeleted: false }, nameof(form.FarmId), "İşletme seçilmelidir.")
            .Check(form.BreedId is null || uow.Find<Breed>(form.BreedId)?.Kind == form.Kind, nameof(form.BreedId), "Seçilen ırk bu türe ait değil.")
            .Check(birthDate <= Today && birthDate > Today.AddYears(-40), nameof(form.BirthMonth), "Doğum ayı bugünden sonra ya da 40 yıldan eski olamaz.")
            .Check(tags.IsSuccess, nameof(form.LastEarTag), tags.Message);
        if (!validator.IsValid) return validator.Fail<IReadOnlyList<SeriesRow>>();

        var prefix = tags.Value[0][..5];
        var taken = uow.QueryAll<Animal>().Where(a => a.EarTag!.StartsWith(prefix) && a.ExitReason != ExitReason.Transfer)
            .Select(a => a.EarTag!).ToHashSet();
        return Result<IReadOnlyList<SeriesRow>>.Ok(tags.Value.Select(t => new SeriesRow(t, taken.Contains(t))).ToList());
    }

    public Result<int> Save(AnimalSeriesForm form) => Write(Permission.EditAnimals, uow =>
    {
        var preview = Preview(uow, form);
        if (!preview.IsSuccess) return Result<int>.Invalid(preview.FieldErrors);
        var taken = preview.Value.Where(r => r.IsTaken).Select(r => r.EarTag).ToList();
        if (taken.Count > 0)
            return Result<int>.Fail($"{taken.Count} küpe numarası zaten kayıtlı: {string.Join(", ", taken.Take(5))}{(taken.Count > 5 ? " ..." : "")}. Hiçbir hayvan eklenmedi.");

        foreach (var row in preview.Value)
        {
            Animal animal = form.Kind == AnimalKind.Cattle ? new Cattle { Use = form.Use } : new SmallRuminant();
            animal.Kind = form.Kind;
            animal.FarmId = form.FarmId;
            animal.BreedId = form.BreedId;
            animal.EarTag = row.EarTag;
            animal.Sex = form.Sex;
            animal.BirthDate = BirthDate(form)!.Value;
            animal.RegisteredOn = Today;
            uow.Add<RegisteredAnimal>(animal);
        }

        return Result<int>.Ok(preview.Value.Count, $"{preview.Value.Count} hayvan eklendi.");
    });

    private static DateOnly? BirthDate(AnimalSeriesForm form) =>
        form is { BirthYear: >= 1900 and <= 9999, BirthMonth: >= 1 and <= 12 } ? new DateOnly(form.BirthYear, form.BirthMonth, 1) : null;
}
