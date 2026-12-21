using VetNexus.Business.Clinic;

namespace VetNexus.Business.Settings;

/// <summary>Liste satırı ve düzenleme formu; yeni kayıtta <c>Id</c> boştur.</summary>
public sealed record BreedForm
{
    public Guid? Id { get; init; }
    public AnimalKind Kind { get; init; }
    public string? Name { get; init; }
    public BreedSize? Size { get; init; }
    public bool IsLocal { get; init; }
    public string? CautionNote { get; init; }
    public int AnimalCount { get; init; }
    public byte[]? RowVersion { get; init; }
}

public sealed record SpeciesForm
{
    public Guid? Id { get; init; }
    public string? Name { get; init; }
    public ExoticClass Class { get; init; }
    public bool IsCitesListed { get; init; }
    public bool RequiresPetvet { get; init; }
    public bool CanBeFoodAnimal { get; init; }
    public ExoticTracking Tracking { get; init; }
    public byte[]? RowVersion { get; init; }

    public string TrackingText => string.Join(", ", Enum.GetValues<ExoticTracking>().Where(t => t != ExoticTracking.None && Tracking.HasFlag(t)).Select(t => t.Text()));
}

public sealed record FeastRow(Guid Id, int Year, DateOnly FirstDay);
public sealed record ConsentTemplateRow(Guid Id, string Name, string Text, byte[] RowVersion);

/// <summary>Ayarlar sayfasındaki tanım listeleri. Yalnız yönetici değiştirir.</summary>
public interface IDefinitionService
{
    IReadOnlyList<BreedForm> Breeds();
    Result SaveBreed(BreedForm form);

    /// <summary>Hayvanlarda kullanılan ırk silinmez.</summary>
    Result DeleteBreed(Guid id);

    IReadOnlyList<SpeciesForm> Species();

    /// <summary>Adı pasif bir türle aynıysa o tür yeniden açılır.</summary>
    Result SaveSpecies(SpeciesForm form);
    Result DeleteSpecies(Guid id);

    IReadOnlyList<FeastRow> Feasts();

    /// <summary>Bayramın ilk günü; aynı yılın eski tarihi varsa değişir.</summary>
    Result SaveFeast(DateOnly firstDay);
    Result DeleteFeast(Guid id);

    IReadOnlyList<LookupItem> CriticalAntibiotics();
    Result AddCriticalAntibiotic(string? name);
    Result DeleteCriticalAntibiotic(Guid id);

    IReadOnlyList<ConsentTemplateRow> ConsentTemplates();
    Result SaveConsentTemplate(Guid id, string? text, byte[]? rowVersion);
}

internal sealed class DefinitionService(ServiceContext context) : ServiceBase(context), IDefinitionService
{
    private const int MaxNameLength = 100, MaxAntibioticLength = 60;

    private Result Delete<T>(Guid id, Func<IUnitOfWork, T, string?> obstacle, Func<T, string> name) where T : BaseEntity => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<T>(id) is not { } entity) return Result.Fail(NotFound);
        if (obstacle(uow, entity) is { } reason) return Result.Fail(reason);
        if (entity is ISoftDelete) entity.IsDeleted = true;
        else uow.Remove(entity);
        return Result.Ok($"{name(entity)} silindi.");
    });

    // --- Irklar ---

    public IReadOnlyList<BreedForm> Breeds() => Read(uow =>
    {
        var counts = uow.QueryAll<RegisteredAnimal>().Where(a => a.BreedId != null).GroupBy(a => a.BreedId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key, g => g.Count);
        return uow.Query<Breed>().AsNoTracking().ToList().OrderBy(b => b.Kind).ThenBy(b => b.Name, StringComparer.Create(Formatting.Turkish, true)).Select(b => new BreedForm
        {
            Id = b.Id, Kind = b.Kind, Name = b.Name, Size = b.Size, IsLocal = b.IsLocalBreed, CautionNote = b.CautionNote, AnimalCount = counts.GetValueOrDefault(b.Id), RowVersion = b.RowVersion
        }).ToList();
    });

    public Result SaveBreed(BreedForm form) => Write(Permission.ManageSettings, uow =>
    {
        var name = Clean(form.Name);
        var breed = form.Id is null ? new Breed() : uow.Find<Breed>(form.Id);
        if (breed is null) return Result.Fail(NotFound);
        var validator = new Validator().Required(name, nameof(form.Name), "Irk adı", MaxNameLength).MaxLength(form.CautionNote, nameof(form.CautionNote), "Dikkat notu", 500)
            .Check(form.Kind is not (AnimalKind.Chicken or AnimalKind.Exotic), nameof(form.Kind), "Bu türde ırk tutulmaz.")
            .Check(form.Id is null || breed.Kind == form.Kind || !uow.QueryAll<RegisteredAnimal>().Any(a => a.BreedId == breed.Id), nameof(form.Kind), "Hayvanlarda kullanılan ırkın türü değişmez.")
            .Check(!uow.Query<Breed>().Any(b => b.Kind == form.Kind && b.Name == name && b.Id != form.Id), nameof(form.Name), "Bu ırk bu tür için zaten kayıtlı.");
        if (!validator.IsValid) return validator.Fail();
        if (form.Id is null) uow.Add(breed);
        else uow.ExpectVersion(breed, form.RowVersion);
        (breed.Kind, breed.Name, breed.Size, breed.IsLocalBreed, breed.CautionNote) = (form.Kind, name!, form.Size, form.IsLocal, Clean(form.CautionNote));
        return Result.Ok($"{breed.Name} ırkı kaydedildi.");
    });

    public Result DeleteBreed(Guid id) => Delete<Breed>(id,
        (uow, b) => uow.QueryAll<RegisteredAnimal>().Count(a => a.BreedId == b.Id) is > 0 and var count ? $"{b.Name} ırkı {count} hayvanda kullanılıyor; silinemez." : null, b => b.Name);

    // --- Egzotik türler ---

    public IReadOnlyList<SpeciesForm> Species() => Read(uow => uow.Query<ExoticSpecies>().AsNoTracking().OrderBy(s => s.Class).ThenBy(s => s.SortOrder).ThenBy(s => s.Name).ToList()
        .Select(s => new SpeciesForm
        {
            Id = s.Id, Name = s.Name, Class = s.Class, IsCitesListed = s.IsCitesListed, RequiresPetvet = s.RequiresPetvet, CanBeFoodAnimal = s.CanBeFoodAnimal, Tracking = s.Tracking,
            RowVersion = s.RowVersion
        }).ToList());

    public Result SaveSpecies(SpeciesForm form) => Write(Permission.ManageSettings, uow =>
    {
        var name = Clean(form.Name);
        var validator = new Validator().Required(name, nameof(form.Name), "Tür adı", MaxNameLength);
        if (!validator.IsValid) return validator.Fail();
        var same = uow.QueryAll<ExoticSpecies>().FirstOrDefault(s => s.Name == name && s.Id != form.Id);
        if (same is not null && (form.Id is not null || !same.IsDeleted)) return validator.Check(false, nameof(form.Name), "Bu tür zaten kayıtlı.").Fail();
        var species = same ?? (form.Id is null ? new ExoticSpecies() : uow.Find<ExoticSpecies>(form.Id));
        if (species is null) return Result.Fail(NotFound);
        if (form.Id is not null) uow.ExpectVersion(species, form.RowVersion);
        else if (same is null)
        {
            species.SortOrder = (uow.Query<ExoticSpecies>().Max(s => (int?)s.SortOrder) ?? 0) + 1;
            uow.Add(species);
        }

        (species.Name, species.Class, species.IsCitesListed, species.RequiresPetvet) = (name!, form.Class, form.IsCitesListed, form.RequiresPetvet);
        (species.CanBeFoodAnimal, species.Tracking, species.IsDeleted) = (form.CanBeFoodAnimal, form.Tracking, false);
        return Result.Ok($"{species.Name} türü kaydedildi.");
    });

    public Result DeleteSpecies(Guid id) => Delete<ExoticSpecies>(id,
        (uow, s) => uow.Query<ExoticAnimal>().Any(a => a.SpeciesId == s.Id) ? $"{s.Name} türünde kayıtlı hayvan var; silinemez." : null, s => s.Name);

    // --- Kurban Bayramı ---

    public IReadOnlyList<FeastRow> Feasts() => Read(uow => uow.Query<FeastOfSacrificeDate>().OrderBy(f => f.Year).Select(f => new FeastRow(f.Id, f.Year, f.FirstDay)).ToList());

    public Result SaveFeast(DateOnly firstDay) => Write(Permission.ManageSettings, uow =>
    {
        var validator = new Validator().Check(firstDay.Year is >= FeastOfSacrificeDate.MinYear and <= FeastOfSacrificeDate.MaxYear, nameof(FeastRow.FirstDay),
            $"Yıl {FeastOfSacrificeDate.MinYear} ile {FeastOfSacrificeDate.MaxYear} arasında olmalıdır.");
        if (!validator.IsValid) return validator.Fail();
        var feast = uow.Query<FeastOfSacrificeDate>().FirstOrDefault(f => f.Year == firstDay.Year);
        if (feast is null) uow.Add(feast = new FeastOfSacrificeDate { Year = firstDay.Year });
        feast.FirstDay = firstDay;
        return Result.Ok($"{firstDay.Year} Kurban Bayramı {firstDay.ToText()} olarak kaydedildi.");
    });

    public Result DeleteFeast(Guid id) => Delete<FeastOfSacrificeDate>(id, (_, _) => null, f => $"{f.Year} yılının bayram tarihi");

    // --- Kritik antibiyotikler ---

    public IReadOnlyList<LookupItem> CriticalAntibiotics() => Read(uow => uow.Query<CriticalAntibiotic>().OrderBy(a => a.Name).Select(a => new LookupItem(a.Id, a.Name)).ToList());

    public Result AddCriticalAntibiotic(string? name) => Write(Permission.ManageSettings, uow =>
    {
        var key = name.ToSearchKey();
        var validator = new Validator().Required(name, nameof(CriticalAntibiotic.Name), "Ad", MaxAntibioticLength)
            .Check(uow.Query<CriticalAntibiotic>().Select(a => a.Name).AsEnumerable().All(n => n.ToSearchKey() != key), nameof(CriticalAntibiotic.Name), "Bu ad listede zaten var.");
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new CriticalAntibiotic { Name = name!.Trim() });
        return Result.Ok($"{name.Trim()} kritik antibiyotiklere eklendi.");
    });

    public Result DeleteCriticalAntibiotic(Guid id) => Delete<CriticalAntibiotic>(id, (_, _) => null, a => a.Name);

    // --- Onam metinleri ---

    public IReadOnlyList<ConsentTemplateRow> ConsentTemplates() => Read(uow => uow.Query<ConsentTemplate>().AsNoTracking().OrderBy(t => t.Type).ThenBy(t => t.SurgeryType).ToList()
        .Select(t => new ConsentTemplateRow(t.Id, NameOf(t), t.RiskText, t.RowVersion)).ToList());

    private static string NameOf(ConsentTemplate template) => template.SurgeryType is { } type ? $"{template.Type.Text()}: {type.Text()}" : template.Type.Text();

    public Result SaveConsentTemplate(Guid id, string? text, byte[]? rowVersion) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<ConsentTemplate>(id) is not { } template) return Result.Fail(NotFound);
        var validator = new Validator().Required(text, "Text", "Risk metni", ConsentTemplate.MaxTextLength);
        if (!validator.IsValid) return validator.Fail();
        uow.ExpectVersion(template, rowVersion);
        template.RiskText = text!.Trim();
        return Result.Ok($"{NameOf(template)} metni kaydedildi. İmzalanmış formlar değişmez.");
    });
}
