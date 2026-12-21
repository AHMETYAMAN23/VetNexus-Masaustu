namespace VetNexus.Business.Animals;

public sealed record ExoticRow(
    Guid Id, string Animal, string Species, ExoticClass Class, ExoticTracking Tracking, string Owner, string Age, Sex Sex, decimal? Grams, IReadOnlyList<string> Alerts)
{
    public string Warning => string.Join(" · ", Alerts);
}

public sealed record CareRow(
    Guid Id, DateOnly Date, string? Enclosure, string Temperature, int? Humidity, string Uvb, DateOnly? NextUvbChange, string? Diet, string? Substrate);

public sealed record AssessmentRow(Guid Id, DateOnly Date, string Veterinarian, string Passed, string Failed, string Conditions, string? Note);

public sealed record ExoticCard(
    IReadOnlyList<CareRow> Care, IReadOnlyList<(DateOnly Day, decimal Grams)> Weights, IReadOnlyList<MoltRecord> Molts, IReadOnlyList<AssessmentRow> Assessments);

public sealed record CareForm
{
    public Guid AnimalId { get; init; }
    public DateOnly Date { get; init; }
    public string? EnclosureSize { get; init; }
    public decimal? HotZone { get; init; }
    public decimal? CoolZone { get; init; }
    public int? Humidity { get; init; }
    public bool HasUvbLamp { get; init; }
    public DateOnly? UvbChangedOn { get; init; }
    public string? Diet { get; init; }
    public string? Substrate { get; init; }
}

public sealed record MoltForm(Guid AnimalId, DateOnly Date, MoltResult Result, string? Note);

public sealed record AssessmentForm
{
    public Guid AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateOnly Date { get; init; }
    public IReadOnlyList<string> Passed { get; init; } = [];
    public IReadOnlyList<string> Failed { get; init; } = [];
    public string? Feather { get; init; }
    public string? Beak { get; init; }
    public string? Nail { get; init; }
    public string? Dental { get; init; }
    public string? Note { get; init; }
}

public enum ExoticRecordKind { Care, Molt, Assessment }

/// <summary>Egzotik hayvanların bakım koşulları, türe özel kayıtları, uyarıları ve gram üzerinden doz hesabı.</summary>
public interface IExoticService
{
    IReadOnlyList<ExoticRow> List(string? search = null, bool onlyWarnings = false);
    ExoticCard Card(Guid animalId);
    Result SaveCare(CareForm form);
    Result AddWeight(Guid animalId, DateOnly date, decimal grams, Guid? veterinarianId);
    Result AddMolt(MoltForm form);
    Result SaveAssessment(AssessmentForm form);
    Result DeleteRecord(ExoticRecordKind kind, Guid id);

    /// <summary>Hayvanın son kilosu (gram).</summary>
    decimal? LastGrams(Guid animalId);
    Result<DoseResult> Dose(decimal grams, decimal milligramsPerKg, decimal milligramsPerMl);
}

internal sealed class ExoticService(ServiceContext context, IAnimalMeasurementService measurements) : ServiceBase(context), IExoticService
{
    private const char Separator = ';';
    private const string NoAnimal = "Egzotik hayvan bulunamadı.";

    private static ExoticSettings Settings(IUnitOfWork uow) => uow.Query<ExoticSettings>().FirstOrDefault() ?? new ExoticSettings();
    private static decimal Grams(decimal kilograms) => Math.Round(kilograms * 1000, 1);

    public IReadOnlyList<ExoticRow> List(string? search, bool onlyWarnings) => Read(uow =>
    {
        var animals = uow.Query<ExoticAnimal>().AsNoTracking().Include(a => a.Species).Include(a => a.OwnerCustomer).Include(a => a.Farm).Where(a => a.ExitedOn == null).ToList();
        var ids = animals.Select(a => a.Id).ToList();
        var weights = uow.Query<WeightMeasurement>().Where(w => ids.Contains(w.AnimalId)).OrderBy(w => w.Date).ThenBy(w => w.CreatedAt).ToList().ToLookup(w => w.AnimalId, w => Grams(w.Kilograms));
        var care = uow.Query<CareCondition>().Where(c => ids.Contains(c.AnimalId)).OrderByDescending(c => c.Date).ThenByDescending(c => c.CreatedAt).ToList().ToLookup(c => c.AnimalId);
        var settings = Settings(uow);
        return animals.Select(a =>
            {
                var own = weights[a.Id].ToList();
                return new ExoticRow(a.Id, a.Identity, a.Species.Name, a.Class, a.Species.Tracking, a.OwnerCustomer?.DisplayName ?? a.Farm?.Name ?? "", a.AgeInDays(Today).ToAgeText(), a.Sex,
                    own.Count == 0 ? null : own[^1], ExoticRules.Warnings(a, care[a.Id].FirstOrDefault(), own, settings, Today));
            }).Where(r => r.Animal.Matches(search) || r.Species.Matches(search) || r.Owner.Matches(search)).Where(r => !onlyWarnings || r.Alerts.Count > 0)
            .OrderBy(r => r.Class).ThenBy(r => r.Species).ThenBy(r => r.Animal).ToList();
    });

    public ExoticCard Card(Guid animalId) => Read(uow =>
    {
        var interval = Settings(uow).UvbChangeIntervalDays;
        static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p)));
        static string Items(string? stored) => (stored ?? "").Replace(Separator.ToString(), ", ");
        return new ExoticCard(
            uow.Query<CareCondition>().Where(c => c.AnimalId == animalId).OrderByDescending(c => c.Date).ThenByDescending(c => c.CreatedAt).ToList().Select(c => new CareRow(c.Id, c.Date, c.EnclosureSize,
                Join(c.HotZoneCelsius is { } hot ? $"sıcak {hot.ToAmount()} °C" : null, c.CoolZoneCelsius is { } cool ? $"serin {cool.ToAmount()} °C" : null), c.HumidityPercent,
                c.HasUvbLamp ? $"Var{(c.UvbChangedOn is { } day ? $", değişim {day.ToText()}" : "")}" : "Yok", c.HasUvbLamp ? c.UvbChangedOn?.AddDays(interval) : null, c.Diet, c.Substrate)).ToList(),
            uow.Query<WeightMeasurement>().Where(w => w.AnimalId == animalId).OrderBy(w => w.Date).ToList().Select(w => (w.Date, Grams(w.Kilograms))).ToList(),
            uow.Query<MoltRecord>().AsNoTracking().Where(m => m.AnimalId == animalId).OrderByDescending(m => m.Date).ToList(),
            uow.Query<ExoticAssessment>().AsNoTracking().Include(a => a.Veterinarian).Where(a => a.AnimalId == animalId).OrderByDescending(a => a.Date).ThenByDescending(a => a.CreatedAt).ToList()
                .Select(a => new AssessmentRow(a.Id, a.Date, a.Veterinarian.FullName, Items(a.PassedItems), Items(a.FailedItems), Join(a.FeatherCondition is { } f ? $"Tüy: {f}" : null,
                    a.BeakCondition is { } b ? $"Gaga: {b}" : null, a.NailCondition is { } n ? $"Tırnak: {n}" : null, a.DentalCondition is { } d ? $"Diş: {d}" : null), a.Note)).ToList());
    });

    private static ExoticAnimal? Find(IUnitOfWork uow, Guid id) => uow.Query<ExoticAnimal>().Include(a => a.Species).FirstOrDefault(a => a.Id == id);

    private Validator ValidateDate(DateOnly date, ExoticAnimal animal) => new Validator().Check(date <= Today, "Date", "Tarih bugünden sonra olamaz.")
        .Check(date >= animal.BirthDate, "Date", "Tarih doğum tarihinden önce olamaz.");

    public Result SaveCare(CareForm form) => Write(Permission.EditRecords, uow =>
    {
        if (Find(uow, form.AnimalId) is not { } animal) return Result.Fail(NoAnimal);
        var changedOn = form.HasUvbLamp ? form.UvbChangedOn : null;
        var validator = ValidateDate(form.Date, animal).MaxLength(form.EnclosureSize, nameof(form.EnclosureSize), "Barınak boyutu", 100).MaxLength(form.Diet, nameof(form.Diet), "Beslenme", 300)
            .MaxLength(form.Substrate, nameof(form.Substrate), "Zemin", 100)
            .Check(form.HotZone is null or (>= 0 and <= 60), nameof(form.HotZone), "Sıcaklık 0–60 °C olmalıdır.")
            .Check(form.CoolZone is null or (>= 0 and <= 60), nameof(form.CoolZone), "Sıcaklık 0–60 °C olmalıdır.")
            .Check(form.HotZone is null || form.CoolZone is null || form.HotZone >= form.CoolZone, nameof(form.HotZone), "Sıcak bölge serin bölgeden düşük olamaz.")
            .Check(form.Humidity is null or (>= 0 and <= 100), nameof(form.Humidity), "Nem 0–100 olmalıdır.")
            .Check(changedOn is null || changedOn <= form.Date, nameof(form.UvbChangedOn), "Lamba değişimi kayıt tarihinden sonra olamaz.")
            .Check(form.HasUvbLamp || form.HotZone is not null || form.CoolZone is not null || form.Humidity is not null || Clean(form.EnclosureSize + form.Diet + form.Substrate) is not null,
                nameof(form.EnclosureSize), "En az bir bakım bilgisi girin.");
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new CareCondition
        {
            AnimalId = animal.Id, Date = form.Date, EnclosureSize = Clean(form.EnclosureSize), HotZoneCelsius = form.HotZone, CoolZoneCelsius = form.CoolZone, HumidityPercent = form.Humidity,
            HasUvbLamp = form.HasUvbLamp, UvbChangedOn = changedOn, Diet = Clean(form.Diet), Substrate = Clean(form.Substrate)
        });
        return Result.Ok($"{animal.Identity}: bakım koşulları kaydedildi.");
    });

    public Result AddWeight(Guid animalId, DateOnly date, decimal grams, Guid? veterinarianId)
    {
        var previous = Read(uow => uow.Query<WeightMeasurement>().Where(w => w.AnimalId == animalId && w.Date <= date).OrderByDescending(w => w.Date).Select(w => (decimal?)w.Kilograms).FirstOrDefault());
        var result = measurements.AddWeight(animalId, date, grams / 1000, veterinarianId);
        if (!result.IsSuccess || previous is not { } kilograms) return result;
        return ExoticRules.WeightLoss(Grams(kilograms), grams, Read(Settings).WeightLossThresholdPercent) is { } loss
            ? Result.Ok($"Kilo kaydedildi. Önceki ölçüme göre %{loss.ToAmount()} kayıp var ({Grams(kilograms):0} g → {grams:0} g).") : result;
    }

    public Result AddMolt(MoltForm form) => Write(Permission.EditRecords, uow =>
    {
        if (Find(uow, form.AnimalId) is not { } animal) return Result.Fail(NoAnimal);
        if (animal.Class != ExoticClass.Reptile) return Result.Fail("Deri değiştirme kaydı yalnız sürüngenlerde tutulur.");
        var validator = ValidateDate(form.Date, animal).MaxLength(form.Note, nameof(form.Note), "Not", 300);
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new MoltRecord { AnimalId = animal.Id, Date = form.Date, Result = form.Result, Note = Clean(form.Note) });
        return Result.Ok($"{animal.Identity}: deri değiştirme kaydedildi.");
    });

    public Result SaveAssessment(AssessmentForm form) => Write(Permission.EditRecords, uow =>
    {
        if (Find(uow, form.AnimalId) is not { } animal) return Result.Fail(NoAnimal);
        var checkList = ExoticRules.CheckList(animal.Class);
        var validator = ValidateDate(form.Date, animal).Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Passed.Count + form.Failed.Count > 0, nameof(form.Passed), "Kontrol listesinden en az bir maddeyi değerlendirin.")
            .Check(!form.Passed.Intersect(form.Failed).Any(), nameof(form.Passed), "Bir madde hem uygun hem uygunsuz olamaz.")
            .Check(form.Passed.Concat(form.Failed).All(checkList.Contains), nameof(form.Passed), "Kontrol listesinde olmayan madde var.")
            .MaxLength(form.Note, nameof(form.Note), "Not", 500);
        foreach (var (value, key, label) in new[] { (form.Feather, nameof(form.Feather), "Tüy"), (form.Beak, nameof(form.Beak), "Gaga"), (form.Nail, nameof(form.Nail), "Tırnak"), (form.Dental, nameof(form.Dental), "Diş") })
            validator.MaxLength(value, key, label, 200);
        if (!validator.IsValid) return validator.Fail();
        var (hasFeather, hasDental) = (animal.Species.Tracking.HasFlag(ExoticTracking.FeatherBeakNail), animal.Species.Tracking.HasFlag(ExoticTracking.DentalCheck));
        uow.Add(new ExoticAssessment
        {
            AnimalId = animal.Id, VeterinarianId = form.VeterinarianId!.Value, Date = form.Date, PassedItems = string.Join(Separator, form.Passed), FailedItems = string.Join(Separator, form.Failed),
            FeatherCondition = hasFeather ? Clean(form.Feather) : null, BeakCondition = hasFeather ? Clean(form.Beak) : null, NailCondition = hasFeather ? Clean(form.Nail) : null,
            DentalCondition = hasDental ? Clean(form.Dental) : null, Note = Clean(form.Note)
        });
        return Result.Ok($"{animal.Identity}: değerlendirme kaydedildi.");
    });

    public Result DeleteRecord(ExoticRecordKind kind, Guid id) => Write(Permission.EditRecords, uow =>
    {
        BaseEntity? record = kind switch
        {
            ExoticRecordKind.Care => uow.Find<CareCondition>(id), ExoticRecordKind.Molt => uow.Find<MoltRecord>(id), _ => uow.Find<ExoticAssessment>(id)
        };
        switch (record)
        {
            case CareCondition care: uow.Remove(care); break;
            case MoltRecord molt: uow.Remove(molt); break;
            case ExoticAssessment assessment: uow.Remove(assessment); break;
            default: return Result.Fail(NotFound);
        }

        return Result.Ok("Kayıt silindi.");
    });

    public decimal? LastGrams(Guid animalId) => Read(uow =>
        uow.Query<WeightMeasurement>().Where(w => w.AnimalId == animalId).OrderByDescending(w => w.Date).ThenByDescending(w => w.CreatedAt).Select(w => (decimal?)w.Kilograms).FirstOrDefault()) is { } kg
        ? Grams(kg) : null;

    public Result<DoseResult> Dose(decimal grams, decimal milligramsPerKg, decimal milligramsPerMl)
    {
        var validator = new Validator().Check(grams > 0, "Grams", "Kilo 0'dan büyük olmalıdır.").Check(milligramsPerKg > 0, "MilligramsPerKg", "Doz 0'dan büyük olmalıdır.")
            .Check(milligramsPerMl > 0, "MilligramsPerMl", "Derişim 0'dan büyük olmalıdır.");
        return validator.IsValid ? ExoticRules.Dose(milligramsPerKg, grams, milligramsPerMl, Read(Settings).SmallVolumeThresholdMl) : validator.Fail<DoseResult>();
    }
}
