namespace VetNexus.Business.Laboratory;

public sealed record LabResultForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public Guid? PanelId { get; init; }
    public SampleType? SampleType { get; init; }
    public DateTime CollectedAt { get; init; }
    public LabSource Source { get; init; } = LabSource.ManualEntry;
    public string? DeviceName { get; init; }
    public string? SampleNo { get; init; }
    public IReadOnlyList<LabInput> Values { get; init; } = [];
}

/// <summary>Panel girişindeki satır; değer ekranda yazılır, referans ve işaret önizlemeden gelir.</summary>
public sealed class LabEntryRow
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string Unit { get; init; }
    public decimal? Value { get; set; }
    public string Reference { get; set; } = "";
    public LabFlag? Flag { get; set; }
}

public sealed record LabPreview(IReadOnlyList<LabValueRow> Values, IReadOnlyList<string> Warnings);

public sealed record LabValueRow(string Code, string Name, string Value, string Reference, LabFlag Flag, string Previous, bool IsCalculated);

public sealed record LabResultRow(
    Guid Id, DateTime Date, Guid AnimalId, string Animal, AnimalKind Kind, string Owner, string Panel, string Summary, SampleType? SampleType, string? SampleNo, LabSource? Source, string? DeviceName,
    string Veterinarian, bool HasUnseenCritical, IReadOnlyList<LabValueRow> Values, IReadOnlyList<string> Warnings);

public sealed record LabTrend(string Title, decimal? Low, decimal? High, IReadOnlyList<(DateOnly Day, decimal Value)> Points);

public sealed record SampleRow(Guid Id, string SampleNo, DateTime CollectedAt, string Animal, string Owner, SampleType Type, string? Panel, string Veterinarian, bool HasResult);

public sealed record SampleForm(Guid? AnimalId, Guid? VeterinarianId, SampleType? Type, Guid? PanelId);

/// <summary>Laboratuvar sonuçları ve numuneler.</summary>
public interface ILaboratoryService
{
    IReadOnlyList<LookupItem> Panels();

    /// <summary>Panelin boş değer satırları; hayvan seçiliyse referans aralıklarıyla.</summary>
    IReadOnlyList<LabEntryRow> EntryRows(Guid panelId, Guid? animalId);

    /// <summary>Kaydetmeden işaretleri, anyon açığını ve uyarıları hesaplar.</summary>
    Result<LabPreview> Preview(Guid animalId, Guid panelId, IReadOnlyList<LabInput> values);
    Result<Guid> Save(LabResultForm form);

    /// <param name="onlyUnseenCritical">Yalnız henüz "görüldü" denmemiş kritik değerli sonuçlar; tarih aralığına bakılmaz.</param>
    IReadOnlyList<LabResultRow> List(DateOnly from, DateOnly to, string? search = null, bool onlyUnseenCritical = false);
    LabTrend Trend(Guid animalId, string code);
    Result AcknowledgeCritical(Guid id);
    Result Delete(Guid id);

    IReadOnlyList<SampleRow> Samples();

    /// <summary>Numune numarası verir; cihaz dosyasındaki numara hayvanı kesin olarak bulur.</summary>
    Result<string> CreateSample(SampleForm form);
}

internal sealed class LaboratoryService(ServiceContext context) : ServiceBase(context), ILaboratoryService
{
    private const int SampleListDays = 60;

    public IReadOnlyList<LookupItem> Panels() => Read(uow => uow.Query<LabPanel>().OrderBy(p => p.SortOrder).ThenBy(p => p.Name).Select(p => new LookupItem(p.Id, p.Name)).ToList());

    public IReadOnlyList<LabEntryRow> EntryRows(Guid panelId, Guid? animalId) => Read(uow =>
    {
        var animal = uow.Find<RegisteredAnimal>(animalId);
        return uow.Query<LabParameter>().AsNoTracking().Include(p => p.ReferenceRanges).Where(p => p.PanelId == panelId).OrderBy(p => p.SortOrder).ToList().Select(p =>
        {
            var range = animal is null ? null : LabRules.RangeFor(p, animal, Today);
            return new LabEntryRow { Code = p.Code, Name = p.Name, Unit = p.Unit, Reference = Reference(range?.Low, range?.High, p.Decimals) };
        }).ToList();
    });

    private static string Reference(decimal? low, decimal? high, int decimals) =>
        low is null || high is null ? "" : $"{low.Value.ToString("N" + decimals, Formatting.Turkish)} – {high.Value.ToString("N" + decimals, Formatting.Turkish)}";

    public Result<LabPreview> Preview(Guid animalId, Guid panelId, IReadOnlyList<LabInput> values) => Read(uow =>
    {
        if (uow.Find<RegisteredAnimal>(animalId) is not { } animal) return Result<LabPreview>.Fail("Hayvan seçilmelidir.");
        var writer = new LabResultWriter(uow, Now);
        var evaluated = writer.Evaluate(animal, panelId, values);
        if (!evaluated.IsSuccess) return Result<LabPreview>.Fail(evaluated.Message);
        var previous = new Dictionary<string, LabValue>();
        foreach (var value in Values(uow, animalId).SelectMany(t => t.Values)) previous[value.Code] = value;
        return new LabPreview(evaluated.Value.Select(v => Row(v, previous.GetValueOrDefault(v.Code))).ToList(), LabRules.Warnings(evaluated.Value, animal, writer.Settings, Today));
    });

    private static List<TestResult> Values(IUnitOfWork uow, Guid animalId) =>
        uow.Query<TestResult>().AsNoTracking().Include(t => t.Values).Where(t => t.AnimalId == animalId && t.PanelId != null).OrderBy(t => t.Date).ThenBy(t => t.CreatedAt).ToList();

    private static LabValueRow Row(LabValue value, LabValue? previous) => new(value.Code, value.ParameterName, LabRules.Text(value), Reference(value.RefLow, value.RefHigh, value.Decimals), value.Flag,
        previous is null ? "" : $"{previous.Value.ToString("N" + previous.Decimals, Formatting.Turkish)} {(value.Value > previous.Value ? "↑" : value.Value < previous.Value ? "↓" : "=")}",
        value.IsCalculated);

    public Result<Guid> Save(LabResultForm form) => Write(Permission.EditRecords, uow =>
    {
        var result = new LabResultWriter(uow, Now).Add(form);
        return result.IsSuccess ? Result<Guid>.Ok(result.Value.Id, result.Message)
            : result.FieldErrors.Count > 0 ? Result<Guid>.Invalid(result.FieldErrors) : Result<Guid>.Fail(result.Message);
    });

    public IReadOnlyList<LabResultRow> List(DateOnly from, DateOnly to, string? search, bool onlyUnseenCritical) => Read(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var settings = uow.Query<LabSettings>().FirstOrDefault() ?? new LabSettings();
        var tests = uow.Query<TestResult>().AsNoTracking().Include(t => t.Values).Include(t => t.Panel).Include(t => t.Animal.Farm).Include(t => t.Animal.OwnerCustomer).Include(t => t.Veterinarian)
            .Where(t => t.PanelId != null).Where(t => onlyUnseenCritical
                ? !t.IsCriticalAcknowledged && t.Values.Any(v => v.Flag == LabFlag.CriticalLow || v.Flag == LabFlag.CriticalHigh)
                : t.Date >= start && t.Date < end).OrderByDescending(t => t.Date).ToList();
        var ids = tests.Select(t => t.AnimalId).Distinct().ToList();
        var history = uow.Query<TestResult>().AsNoTracking().Include(t => t.Values).Where(t => ids.Contains(t.AnimalId) && t.PanelId != null).ToList().ToLookup(t => t.AnimalId);
        return tests.Select(t =>
        {
            var earlier = history[t.AnimalId].Where(h => h.Date < t.Date).OrderByDescending(h => h.Date).SelectMany(h => h.Values).ToList();
            return new LabResultRow(t.Id, t.Date, t.AnimalId, t.Animal.Identity, t.Animal.Kind, t.Animal.Farm?.Name ?? t.Animal.OwnerCustomer?.DisplayName ?? "", t.Panel!.Name, t.Summary, t.SampleType,
                t.SampleNo, t.Source, t.DeviceName, t.Veterinarian.FullName, t.HasCriticalValue && !t.IsCriticalAcknowledged,
                t.Values.Select(v => Row(v, earlier.Find(e => e.Code == v.Code))).ToList(), LabRules.Warnings(t.Values, t.Animal, settings, Today));
        }).Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Owner.Matches(search) || r.SampleNo.Matches(search) || r.Panel.Matches(search)).ToList();
    });

    public LabTrend Trend(Guid animalId, string code) => Read(uow =>
    {
        var points = Values(uow, animalId).SelectMany(t => t.Values.Where(v => v.Code == code).Select(v => (Day: DateOnly.FromDateTime(t.Date), Value: v))).ToList();
        return points.Count == 0 ? new LabTrend("", null, null, [])
            : new LabTrend($"{points[^1].Value.ParameterName} ({points[^1].Value.Unit})", points[^1].Value.RefLow, points[^1].Value.RefHigh, points.Select(p => (p.Day, p.Value.Value)).ToList());
    });

    public Result AcknowledgeCritical(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<TestResult>(id) is not { } test) return Result.Fail(NotFound);
        test.IsCriticalAcknowledged = true;
        return Result.Ok("Kritik değer görüldü olarak işaretlendi.");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<TestResult>(id) is not { PanelId: not null } test) return Result.Fail(NotFound);
        if (uow.Query<IncomingResult>().Any(r => r.TestResultId == id)) return Result.Fail("Cihazdan aktarılıp onaylanmış sonuç silinemez.");
        uow.Remove(test);
        return Result.Ok("Laboratuvar sonucu silindi.");
    });

    public IReadOnlyList<SampleRow> Samples() => Read(uow =>
    {
        var from = Now.AddDays(-SampleListDays);
        var used = uow.Query<TestResult>().Where(t => t.SampleNo != null).Select(t => t.SampleNo!).ToHashSet();
        return uow.Query<Sample>().AsNoTracking().Include(s => s.Animal.Farm).Include(s => s.Animal.OwnerCustomer).Include(s => s.Panel).Include(s => s.Veterinarian).Where(s => s.CollectedAt >= from)
            .OrderByDescending(s => s.CollectedAt).ToList().Select(s => new SampleRow(s.Id, s.SampleNo, s.CollectedAt, s.Animal.Identity, s.Animal.Farm?.Name ?? s.Animal.OwnerCustomer?.DisplayName ?? "",
                s.Type, s.Panel?.Name, s.Veterinarian.FullName, used.Contains(s.SampleNo))).ToList();
    });

    public Result<string> CreateSample(SampleForm form) => Write(Permission.EditRecords, uow =>
    {
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId);
        var validator = new Validator().Check(animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Type is not null, nameof(form.Type), "Numune türü seçilmelidir.");
        if (!validator.IsValid) return validator.Fail<string>();
        var prefix = $"N-{Today:yyMMdd}-";
        var used = uow.Query<Sample>().Where(s => s.SampleNo.StartsWith(prefix)).Select(s => s.SampleNo).ToList()
            .Concat(uow.Query<TestResult>().Where(t => t.SampleNo != null && t.SampleNo.StartsWith(prefix)).Select(t => t.SampleNo!)).Select(n => int.TryParse(n[prefix.Length..], out var no) ? no : 0);
        var sample = new Sample
        {
            SampleNo = $"{prefix}{used.DefaultIfEmpty(0).Max() + 1:0000}", AnimalId = animal!.Id, VeterinarianId = form.VeterinarianId!.Value, Type = form.Type!.Value, PanelId = form.PanelId,
            CollectedAt = Now
        };
        uow.Add(sample);
        return Result<string>.Ok(sample.SampleNo, $"{animal.Identity}: numune no {sample.SampleNo}. Etikete ve cihaza bu numarayı yazın.");
    });
}
