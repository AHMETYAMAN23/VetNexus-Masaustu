using VetNexus.Business.Preventive;

namespace VetNexus.Business.Reproduction;

/// <summary>Toplu girişte bir satır; litre ekranda yazılır, boş satır kaydedilmez.</summary>
public sealed class MilkEntryRow
{
    public required Guid AnimalId { get; init; }
    public required string Animal { get; init; }
    public required int LactationNo { get; init; }
    public decimal? LastAverage { get; init; }
    public bool HasAlert { get; init; }
    public decimal? Litres { get; set; }
}

public sealed record MilkEntryForm(Guid? FarmId, DateOnly Date, MilkingSession? Session, IReadOnlyList<MilkEntryRow> Rows);

public sealed record MilkDropRow(Guid AnimalId, string Animal, string Farm, decimal LastAverage, decimal PreviousAverage, decimal DropPercent);

public sealed record MilkCurve(string Title, IReadOnlyList<DailyMilk> Days);

/// <summary>Süt verimi: günlük ölçüm girişi, laktasyon eğrisi ve verim düşüşü uyarıları.</summary>
public interface IMilkService
{
    /// <summary>Sağmal ineği olan işletmeler.</summary>
    IReadOnlyList<LookupItem> Farms();

    /// <param name="farmId">İşletme.</param>
    /// <param name="date">Ölçüm günü.</param>
    /// <param name="session">Boşsa günlük toplam.</param>
    IReadOnlyList<MilkEntryRow> EntryList(Guid farmId, DateOnly date, MilkingSession? session);

    /// <summary>Var olan ölçümün üzerine yazar. Bir günde ya günlük toplam ya da sabah/akşam tutulur.</summary>
    Result Save(MilkEntryForm form);

    /// <summary>İşletmenin son günlerdeki toplam sütü.</summary>
    MilkCurve FarmCurve(Guid farmId, int days = 30);

    /// <summary>Son doğumdan (en çok 305 gün) bugüne günlük verim.</summary>
    MilkCurve LactationCurve(Guid animalId);
    IReadOnlyList<MilkDropRow> Drops();
}

internal sealed class MilkService(ServiceContext context) : ServiceBase(context), IMilkService
{
    private const int OldestEntryDays = 60;

    private static IQueryable<Cattle> Cows(IUnitOfWork uow) => PreventiveCalendar.Animals(uow).OfType<Cattle>().Where(c => c.Sex == Sex.Female);

    public IReadOnlyList<LookupItem> Farms() => Read(uow => Cows(uow).Where(c => c.FarmId != null).ToList().Where(c => c.GivesMilk(Today)).GroupBy(c => c.FarmId!.Value)
        .Select(g => new LookupItem(g.Key, $"{g.First().Farm!.Name} ({g.Count()} sağmal)")).OrderBy(f => f.Text).ToList());

    public IReadOnlyList<MilkEntryRow> EntryList(Guid farmId, DateOnly date, MilkingSession? session) => Read(uow =>
    {
        var existing = uow.Query<MilkMeasurement>().Where(m => m.Animal.FarmId == farmId && m.Date == date && m.Session == session).ToList()
            .GroupBy(m => m.AnimalId).ToDictionary(g => g.Key, g => g.First().Litres);
        var drops = MilkRules.Drops(uow, Today);
        return Cows(uow).Where(c => c.FarmId == farmId).ToList().Where(c => c.GivesMilk(date)).OrderBy(c => c.Identity).Select(c =>
        {
            var drop = drops.GetValueOrDefault(c.Id);
            return new MilkEntryRow
            {
                AnimalId = c.Id, Animal = c.Identity, LactationNo = c.LactationNo, LastAverage = drop?.LastAverage, HasAlert = drop is { IsAlert: true },
                Litres = existing.TryGetValue(c.Id, out var litres) ? litres : null
            };
        }).ToList();
    });

    public Result Save(MilkEntryForm form) => Write(Permission.EditRecords, uow =>
    {
        var entries = form.Rows.Where(r => r.Litres is not null).ToDictionary(r => r.AnimalId, r => Math.Round(r.Litres!.Value, 1));
        var cows = Cows(uow).Where(c => c.FarmId == form.FarmId).ToList().Where(c => c.GivesMilk(form.Date)).ToDictionary(c => c.Id, c => c.Identity);
        var ofDay = uow.Query<MilkMeasurement>().Where(m => m.Animal.FarmId == form.FarmId && m.Date == form.Date).ToList().Where(m => entries.ContainsKey(m.AnimalId)).ToList();
        var conflicts = ofDay.Where(m => m.Session is null != form.Session is null).Select(m => cows.GetValueOrDefault(m.AnimalId)).Distinct().Order().ToList();
        var validator = new Validator().Check(form.FarmId is not null, nameof(form.FarmId), "İşletme seçilmelidir.")
            .Check(form.Date <= Today, nameof(form.Date), "İleri tarihli süt ölçümü girilemez.")
            .Check(form.Date >= Today.AddDays(-OldestEntryDays), nameof(form.Date), $"En fazla {OldestEntryDays} gün öncesine ölçüm girilebilir.")
            .Check(entries.Count > 0, nameof(form.Rows), "En az bir ineğin litresini yazın.")
            .Check(entries.Values.All(l => l is >= 0 and <= MilkMeasurement.MaxLitres), nameof(form.Rows), $"Litre 0 ile {MilkMeasurement.MaxLitres:0} arasında olmalıdır.")
            .Check(entries.Keys.All(cows.ContainsKey), nameof(form.Rows), "Yalnız bu işletmenin sağmal ineklerine ölçüm girilebilir. Listeyi yenileyin.")
            .Check(conflicts.Count == 0, nameof(form.Session), form.Session is null
                ? $"Bu gün sabah/akşam ölçümü girilmiş inekler var ({string.Join(", ", conflicts)}); günlük toplam yerine sağım seçin."
                : $"Bu gün günlük toplamı girilmiş inekler var ({string.Join(", ", conflicts)}); sağım yerine günlük toplamı düzeltin.");
        if (!validator.IsValid) return validator.Fail();

        var (added, changed) = (0, 0);
        foreach (var (animalId, litres) in entries)
        {
            if (ofDay.Find(m => m.AnimalId == animalId && m.Session == form.Session) is not { } measurement)
            {
                uow.Add(new MilkMeasurement { AnimalId = animalId, Date = form.Date, Session = form.Session, Litres = litres });
                added++;
            }
            else if (measurement.Litres != litres)
            {
                measurement.Litres = litres;
                changed++;
            }
        }

        return Result.Ok($"Süt ölçümleri kaydedildi: {added} yeni, {changed} değişen. Toplam {entries.Values.Sum():N1} litre.");
    });

    public MilkCurve FarmCurve(Guid farmId, int days) => Read(uow =>
    {
        var from = Today.AddDays(1 - Math.Clamp(days, 7, MilkRules.LactationDays));
        return new MilkCurve($"{uow.Find<Farm>(farmId)?.Name}: günlük toplam süt",
            MilkRules.Daily(uow.Query<MilkMeasurement>().Where(m => m.Animal.FarmId == farmId && m.Date >= from && m.Date <= Today).ToList()));
    });

    public MilkCurve LactationCurve(Guid animalId) => Read(uow =>
    {
        if (uow.Find<RegisteredAnimal>(animalId) is not Cattle cow) return new MilkCurve("", []);
        var from = Today.AddDays(-MilkRules.LactationDays);
        var birth = uow.Query<ReproductionRecord>().Where(r => r.AnimalId == animalId && r.Event == ReproductionEventType.Birth).Max(r => (DateOnly?)r.Date);
        if (birth > from) from = birth.Value;
        return new MilkCurve($"{cow.Identity}: günlük verim{(birth is { } day ? $" (son doğum {day.ToText()})" : "")}",
            MilkRules.Daily(uow.Query<MilkMeasurement>().Where(m => m.AnimalId == animalId && m.Date >= from && m.Date <= Today).ToList()));
    });

    public IReadOnlyList<MilkDropRow> Drops() => Read(uow =>
    {
        var alerts = MilkRules.Drops(uow, Today).Where(d => d.Value.IsAlert).ToDictionary();
        return Cows(uow).Where(c => alerts.Keys.Contains(c.Id)).ToList().Select(c => new MilkDropRow(c.Id, c.Identity, c.Farm?.Name ?? "", alerts[c.Id].LastAverage,
            alerts[c.Id].PreviousAverage, Math.Round(alerts[c.Id].Rate * 100))).OrderByDescending(d => d.DropPercent).ToList();
    });
}
