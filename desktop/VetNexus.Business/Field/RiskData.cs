using VetNexus.Business.Laboratory;
using VetNexus.Business.Preventive;
using VetNexus.Business.Reproduction;

namespace VetNexus.Business.Field;

/// <param name="From">Boşsa bitişten 30 gün önce.</param>
/// <param name="To">Boşsa bugün.</param>
public sealed record RiskFilter(AnimalGroup? Group = null, DateOnly? From = null, DateOnly? To = null, Guid? VeterinarianId = null);

/// <summary>Risk hesabının girdilerini kayıtlardan toplar.</summary>
internal sealed class RiskData
{
    private const int LabDays = 30;

    public required IReadOnlyList<FarmRisk> Farms { get; init; }

    /// <summary>Hayvan başına hastalık işareti (0–1); yalnız işareti olanlar.</summary>
    public required IReadOnlyDictionary<Guid, double> AnimalSignals { get; init; }

    public static RiskData Load(IUnitOfWork uow, RiskFilter filter, DateOnly today)
    {
        var to = filter.To ?? today;
        var from = filter.From ?? to.AddDays(-RiskRules.WindowDays);
        var since = to.AddDays(-Math.Max(RiskRules.NoDataDays, to.DayNumber - from.DayNumber)).ToDateTime(TimeOnly.MinValue);
        var until = to.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var farms = uow.Query<Farm>().AsNoTracking().Where(f => filter.VeterinarianId == null || f.ResponsibleVeterinarianId == filter.VeterinarianId).ToList();
        var animals = uow.Query<RegisteredAnimal>().AsNoTracking().Where(a => a.FarmId != null && a.ExitedOn == null).ToList()
            .Where(a => filter.Group is null || a.Kind.Group() == filter.Group).ToList();
        var farmOf = animals.ToDictionary(a => a.Id, a => a.FarmId!.Value);
        var signals = Signals(uow, animals, to);
        var drops = MilkRules.Drops(uow, to);
        var calendar = new PreventiveCalendar(uow, to);

        var visits = uow.Query<Examination>().Where(e => e.Date >= since && e.Date < until)
            .Select(e => new { e.AnimalId, e.Date, e.Temperature, e.Complaint, e.Findings, e.Diagnosis }).ToList()
            .Select(e => (e.AnimalId, Day: DateOnly.FromDateTime(e.Date), Symptoms: SymptomReader.Read(e.Temperature, e.Complaint, e.Findings, e.Diagnosis)))
            .Concat(uow.Query<Appointment>().Where(a => a.AnimalId != null && a.StartsAt >= since && a.StartsAt < until && a.Status != AppointmentStatus.Cancelled)
                .Select(a => new { a.AnimalId, a.StartsAt, a.Complaint }).ToList()
                .Select(a => (AnimalId: a.AnimalId!.Value, Day: DateOnly.FromDateTime(a.StartsAt), Symptoms: SymptomReader.Read(null, a.Complaint))))
            .Where(v => farmOf.ContainsKey(v.AnimalId)).ToLookup(v => farmOf[v.AnimalId]);
        var sinceDay = DateOnly.FromDateTime(since);
        var sizes = animals.OfType<PoultryFlock>().ToDictionary(f => f.Id, f => f.InitialCount);
        var deaths = uow.Query<PoultryDeath>().AsNoTracking().Where(d => d.Date >= sinceDay && d.Date <= to).ToList().Where(d => sizes.ContainsKey(d.FlockId))
            .ToLookup(d => farmOf[d.FlockId], d => new DeathEvent(d.Date, sizes[d.FlockId] == 0 ? 0 : (double)d.Count / sizes[d.FlockId], d.FlockId));
        var applied = uow.Query<PreventiveApplication>().Where(a => !a.IsSkipped && a.Date >= since && a.Date < until).Select(a => new { a.AnimalId, a.Date }).ToList()
            .Where(a => farmOf.ContainsKey(a.AnimalId)).ToLookup(a => farmOf[a.AnimalId], a => DateOnly.FromDateTime(a.Date));
        var byFarm = animals.ToLookup(a => a.FarmId!.Value);

        var inputs = farms.Where(f => filter.Group is null || byFarm[f.Id].Any()).Select(farm =>
        {
            var own = byFarm[farm.Id].ToList();
            var compliance = own.Select(calendar.ComplianceOf).OfType<PreventiveCompliance>().ToList();
            var milk = own.Where(a => drops.ContainsKey(a.Id)).Select(a => drops[a.Id]).ToList();
            var dropped = milk.Where(d => d.IsAlert).ToList();
            var days = visits[farm.Id].Select(v => v.Day).Concat(deaths[farm.Id].Select(d => d.Date)).Concat(applied[farm.Id]).ToList();
            return new FarmRiskInput(farm.Id, farm.Name, farm.District, farm.Village)
            {
                Location = GeoPoint.Of(farm), HasPoultry = own.Any(a => a is PoultryFlock), HasRuminants = own.Any(a => a.Kind.HasEarTag()),
                HealthSignal = own.Count == 0 ? 0 : own.Average(a => signals.GetValueOrDefault(a.Id)),
                Coverage = compliance.Count == 0 ? null : compliance.Average(c => c.Coverage), DelayRate = compliance.Count == 0 ? null : compliance.Average(c => c.DelayRate),
                Visits = visits[farm.Id].Select(v => (v.Day, v.Symptoms)).ToList(), Deaths = deaths[farm.Id].ToList(), LastRecordOn = days.Count == 0 ? null : days.Max(),
                Milk = milk.Count == 0 ? null : new MilkDropSummary(milk.Count, dropped.Count, dropped.Select(d => RiskRules.MilkSeverity((double)d.Rate)).DefaultIfEmpty().Average())
            };
        }).ToList();
        return new RiskData { Farms = RiskRules.Calculate(inputs, from, to), AnimalSignals = signals };
    }

    private static Dictionary<Guid, double> Signals(IUnitOfWork uow, List<RegisteredAnimal> animals, DateOnly to)
    {
        var result = new Dictionary<Guid, double>();
        var settings = uow.Query<LabSettings>().FirstOrDefault() ?? new LabSettings();
        var (since, until) = (to.AddDays(-LabDays).ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var results = uow.Query<TestResult>().AsNoTracking().Include(r => r.Values).Where(r => r.PanelId != null && r.Date >= since && r.Date < until).ToList().ToLookup(r => r.AnimalId);
        var vaccines = uow.Query<PreventiveProcedure>().AsNoTracking().Where(p => p.TargetKind == AnimalKind.Chicken && p.Rule == RuleType.AgeBased && p.MaxAgeDays != null).ToList();
        var given = uow.Query<PreventiveApplication>().Where(a => a.Procedure.TargetKind == AnimalKind.Chicken).Select(a => new { a.AnimalId, a.ProcedureId }).ToList()
            .Select(a => (a.AnimalId, a.ProcedureId)).ToHashSet();
        foreach (var animal in animals)
        {
            var latest = results[animal.Id].OrderByDescending(r => r.Date).SelectMany(r => r.Values).GroupBy(v => v.Code).ToDictionary(g => g.Key, g => g.First().Value);
            var signal = animal is PoultryFlock flock
                ? RiskRules.FlockSignal(flock, vaccines.Any(v => flock.AgeInDays(to) > v.MaxAgeDays && !given.Contains((flock.Id, v.Id))))
                : LabRules.RiskSignal(latest, LabRules.IsDairyCow(animal, to), settings);
            if (signal > 0) result[animal.Id] = signal;
        }

        return result;
    }
}
