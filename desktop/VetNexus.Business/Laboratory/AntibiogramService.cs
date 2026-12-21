namespace VetNexus.Business.Laboratory;

public sealed record AntibiogramForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateOnly Date { get; init; }
    public SampleType? SampleType { get; init; }
    public string? Pathogen { get; init; }
    public IReadOnlyList<(string Antibiotic, SusceptibilityResult Result)> Results { get; init; } = [];
}

public sealed record AntibiogramFilter(DateOnly From, DateOnly To, string? District = null, Guid? FarmId = null, AnimalKind? Kind = null);

public sealed record AntibiogramRow(
    Guid Id, DateOnly Date, string Animal, AnimalKind Kind, string Owner, string? District, SampleType? SampleType, string Pathogen, string Susceptible, string Intermediate, string Resistant,
    string Veterinarian);

public sealed record PathogenSummary(string Pathogen, int Isolates, string MostEffective);

/// <param name="Antibiotics">Sütun sırası.</param>
/// <param name="Cells">Etken–antibiyotik çiftleri; test edilmemiş çift yer almaz.</param>
public sealed record ResistanceTable(IReadOnlyList<PathogenSummary> Pathogens, IReadOnlyList<string> Antibiotics, IReadOnlyList<ResistanceCell> Cells, IReadOnlyList<AntibiogramRow> Tests);

public sealed record FarmScoreRow(Guid FarmId, string Farm, string District, int Animals, int Treatments, StewardshipScore Score)
{
    public string Grade => Score.Grade;
    public decimal MonthlyPer100 => Score.MonthlyPer100;
    public decimal CriticalPercent => Score.CriticalPercent;
    public decimal UntestedPercent => Score.UntestedPercent;
}

/// <summary>Antibiyogram girişi, bölgesel direnç tablosu ve işletmelerin akılcı antibiyotik skoru.</summary>
public interface IAntibiogramService
{
    IReadOnlyList<string> Districts();
    ResistanceTable Table(AntibiogramFilter filter);

    /// <summary>Hayvanı olan işletmeler, en kötü skor önce.</summary>
    IReadOnlyList<FarmScoreRow> Scores();
    Result<Guid> Save(AntibiogramForm form);
    Result Delete(Guid id);
}

internal sealed class AntibiogramService(ServiceContext context) : ServiceBase(context), IAntibiogramService
{
    private const int MaxNameLength = 100;

    public IReadOnlyList<string> Districts() => Read(uow => uow.Query<Farm>().Select(f => f.District).Distinct().OrderBy(d => d).ToList());

    public ResistanceTable Table(AntibiogramFilter filter) => Read(uow =>
    {
        var tests = AntibiogramData.Load(uow, filter.From, filter.To).Where(a => string.IsNullOrEmpty(filter.District) || string.Equals(a.District, filter.District, StringComparison.OrdinalIgnoreCase))
            .Where(a => filter.FarmId is null || a.Test.Animal.FarmId == filter.FarmId).Where(a => filter.Kind is null || a.Test.Animal.Kind == filter.Kind).ToList();
        var cells = ResistanceRules.Cells(tests.SelectMany(t => t.Isolates));
        var pathogens = InCatalogOrder(tests.Select(t => t.Test.Pathogen!), AntibioticCatalog.Pathogens).Select(p => new PathogenSummary(p, tests.Count(t => t.Test.Pathogen == p),
            string.Join(", ", ResistanceRules.MostEffective(cells.Where(c => c.Pathogen == p)).Select(c => $"{c.Antibiotic} (%{ResistanceRules.Percent(c.Susceptible, c.Total)})")))).ToList();
        return new ResistanceTable(pathogens, InCatalogOrder(cells.Select(c => c.Antibiotic), AntibioticCatalog.Panel), cells, tests.OrderByDescending(t => t.Test.Date).Select(t =>
        {
            string Names(SusceptibilityResult result) => string.Join(", ", t.Test.Susceptibilities.Where(s => s.Result == result).Select(s => s.Antibiotic).Order());
            var animal = t.Test.Animal;
            return new AntibiogramRow(t.Test.Id, DateOnly.FromDateTime(t.Test.Date), animal.Identity, animal.Kind, animal.Farm?.Name ?? animal.OwnerCustomer?.DisplayName ?? "", t.District,
                t.Test.SampleType, t.Test.Pathogen!, Names(SusceptibilityResult.Susceptible), Names(SusceptibilityResult.Intermediate), Names(SusceptibilityResult.Resistant),
                t.Test.Veterinarian.FullName);
        }).ToList());
    });

    private static List<string> InCatalogOrder(IEnumerable<string> names, IReadOnlyList<string> catalog) => names.Distinct()
        .OrderBy(n => catalog.ToList().FindIndex(c => string.Equals(c, n, StringComparison.OrdinalIgnoreCase)) is >= 0 and var index ? index : int.MaxValue).ThenBy(n => n).ToList();

    public IReadOnlyList<FarmScoreRow> Scores() => Read(uow =>
    {
        var from = Today.AddMonths(-ResistanceRules.ScoreMonths);
        var animals = uow.Query<RegisteredAnimal>().AsNoTracking().Where(a => a.FarmId != null && a.ExitedOn == null).GroupBy(a => a.FarmId!.Value).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(g => g.Key, g => g.Count);
        var criticalNames = uow.Query<CriticalAntibiotic>().Select(c => c.Name).ToList();
        // Tedavi gören hayvan sonradan satılmış olabilir; tedavisi yine işletmenin skoruna girer.
        var treatments = uow.Query<Treatment>().AsNoTracking().Include(t => t.StockItem).Include(t => t.Animal)
            .Where(t => t.StartsOn >= from && t.StartsOn <= Today && t.StockItem.IsAntibiotic && t.Animal.FarmId != null).ToList().ToLookup(t => t.Animal.FarmId!.Value);
        var testDays = uow.Query<TestResult>().Where(t => t.Type == TestType.Antibiogram).Select(t => new { t.AnimalId, t.Date }).ToList().ToLookup(t => t.AnimalId, t => DateOnly.FromDateTime(t.Date));
        bool IsTested(Treatment t) => testDays[t.AnimalId].Any(d => d <= t.StartsOn && d >= t.StartsOn.AddDays(-ResistanceRules.AntibiogramValidDays));
        return uow.Query<Farm>().AsNoTracking().ToList().Where(f => animals.ContainsKey(f.Id)).Select(f =>
        {
            var own = treatments[f.Id].ToList();
            return new FarmScoreRow(f.Id, f.Name, f.District, animals[f.Id], own.Count,
                ResistanceRules.Score(animals[f.Id], own.Count, own.Count(t => AntibioticCatalog.IsCritical(t.StockItem, criticalNames)), own.Count(t => !IsTested(t))));
        }).OrderByDescending(r => r.Score.Points).ThenByDescending(r => r.Treatments).ThenBy(r => r.Farm).ToList();
    });

    public Result<Guid> Save(AntibiogramForm form) => Write(Permission.EditRecords, uow =>
    {
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId);
        var names = form.Results.Select(r => r.Antibiotic.Trim()).ToList();
        var validator = new Validator().Check(animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Date <= Today, nameof(form.Date), "Numune tarihi ileri bir tarih olamaz.").Check(form.SampleType is not null, nameof(form.SampleType), "Numune türü seçilmelidir.")
            .Required(form.Pathogen, nameof(form.Pathogen), "İzole edilen etken", MaxNameLength)
            .Check(names.Count > 0, nameof(form.Results), "En az bir antibiyotik sonucu girilmelidir.")
            .Check(names.All(n => n.Length is > 0 and <= MaxNameLength), nameof(form.Results), "Antibiyotik adı yazılmalıdır.")
            .Check(names.Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Count, nameof(form.Results), "Aynı antibiyotik iki kez girilemez.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var pathogen = form.Pathogen!.Trim();
        pathogen = AntibioticCatalog.Pathogens.FirstOrDefault(p => string.Equals(p, pathogen, StringComparison.OrdinalIgnoreCase)) ?? pathogen;
        var test = new TestResult
        {
            AnimalId = animal!.Id, VeterinarianId = form.VeterinarianId!.Value, Date = form.Date.ToDateTime(new TimeOnly(12, 0)), Type = TestType.Antibiogram, SampleType = form.SampleType,
            Pathogen = pathogen, IsPositive = true, Summary = $"{pathogen}: {form.Results.Count(r => r.Result == SusceptibilityResult.Resistant)} dirençli / {names.Count} antibiyotik",
            Susceptibilities = form.Results.Select(r => new AntibioticSusceptibility { Antibiotic = r.Antibiotic.Trim(), Result = r.Result }).ToList()
        };
        uow.Add(test);
        return Result<Guid>.Ok(test.Id, $"{animal.Identity}: antibiyogram kaydedildi.");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<TestResult>(id) is not { Type: TestType.Antibiogram } test) return Result.Fail(NotFound);
        uow.Remove(test);
        return Result.Ok("Antibiyogram silindi.");
    });
}
