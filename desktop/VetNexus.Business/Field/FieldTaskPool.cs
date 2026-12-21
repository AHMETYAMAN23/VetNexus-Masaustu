using System.Text.RegularExpressions;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.Business.Reproduction;

namespace VetNexus.Business.Field;

/// <summary>Bir veterinerin bir gün için yapabileceği saha işleri ve bunların işletme, risk ve ayar bilgileri.</summary>
internal sealed partial class FieldTaskPool
{
    /// <summary>Gecikmişlerin yanında plan gününden 7 gün önce ile 14 gün sonra arasında vadesi gelen işler alınır.</summary>
    public const int DaysBefore = 7, DaysAfter = 14;
    private const int CollectionDays = 60, NeuteringCheckDays = 12, SurgeryCheckDays = 10, CheckupMaxLateDays = 30;

    private readonly Dictionary<Guid, Farm> _farms;
    private readonly Dictionary<Guid, FarmRisk> _risks;
    private readonly Dictionary<string, RiskLevel> _regions;
    private readonly RiskData _risk;
    private readonly Dictionary<string, FieldWork> _tasks = [];
    private readonly DateOnly _today, _date;

    public Veterinarian Veterinarian { get; }
    public FieldSettings Settings { get; }
    public IReadOnlyCollection<FieldWork> Tasks => _tasks.Values;

    /// <param name="uow">Açık iş birimi.</param>
    /// <param name="veterinarian">Çalışma saatleri ve izinleri yüklenmiş veteriner.</param>
    /// <param name="date">Plan günü.</param>
    /// <param name="today">Bugün.</param>
    /// <param name="extraFarms">Riskli olduğu için eklenen işletmeler; işi yoksa gözetim ziyareti olur.</param>
    /// <param name="reproduction">Bekleyen üreme işleri.</param>
    public FieldTaskPool(IUnitOfWork uow, Veterinarian veterinarian, DateOnly date, DateOnly today, IReadOnlyCollection<Guid> extraFarms, IReadOnlyList<ReproductionTask> reproduction)
    {
        (Veterinarian, _date, _today) = (veterinarian, date, today);
        Settings = uow.Query<FieldSettings>().FirstOrDefault() ?? new FieldSettings();
        _farms = uow.Query<Farm>().AsNoTracking().ToDictionary(f => f.Id);
        var animals = PreventiveCalendar.Animals(uow).Where(a => a.FarmId != null && a.ExitedOn == null).ToList()
            .Where(a => veterinarian.Specialties.HasFlag(a.Kind.Group()) && _farms.ContainsKey(a.FarmId!.Value)).ToDictionary(a => a.Id);
        _risk = RiskData.Load(uow, new RiskFilter(), today);
        _risks = _risk.Farms.ToDictionary(r => r.Farm.Id);
        _regions = _risk.Farms.GroupBy(r => r.Farm.District.ToSearchKey()).ToDictionary(g => g.Key, g => g.Max(r => r.Level));

        AddPreventive(uow, animals.Values);
        AddReproduction(animals, reproduction);
        AddCheckups(uow, animals);
        AddCollections(uow);
        var visited = Tasks.Select(t => t.FarmId).ToHashSet();
        foreach (var id in extraFarms.Where(id => _farms.ContainsKey(id) && !visited.Contains(id)))
            Add(new FieldWork(FieldSources.Surveillance, id, id, null, null, null, FieldTaskType.Surveillance, "Gözetim ziyareti", null, 0, Settings.SurveillanceMinutes));
        foreach (var task in uow.Query<FieldTask>().Where(t => t.Status == FieldTaskStatus.Pending && t.FieldPlan.Date >= today
                     && !(t.FieldPlan.Date == date && t.FieldPlan.VeterinarianId == veterinarian.Id)).Select(t => new { t.SourceType, t.SourceId, t.AnimalId }).ToList())
            _tasks.Remove(FieldWork.KeyOf(task.SourceType ?? "", task.SourceId ?? Guid.Empty, task.AnimalId));
    }

    public string? LeaveObstacle => Veterinarian.Leaves.Any(l => DateOnly.FromDateTime(l.StartsAt) <= _date && _date <= DateOnly.FromDateTime(l.EndsAt))
        ? $"{Veterinarian.FullName} bu tarihte izinli." : null;

    private bool IsInWindow(DateOnly due) => due <= _date.AddDays(DaysAfter) && (due < _today || due >= _date.AddDays(-DaysBefore));
    private int DaysLate(DateOnly due) => Math.Max(0, _today.DayNumber - due.DayNumber);
    private void Add(FieldWork task) => _tasks.TryAdd(task.Key, task);

    private void Add(RegisteredAnimal animal, string source, Guid sourceId, FieldTaskType type, string label, DateOnly due, int minutes, bool neverApplied = false) =>
        Add(new FieldWork(source, sourceId, animal.FarmId!.Value, animal.Id, animal.Identity, animal.Kind.Group(), type, label, due, DaysLate(due), minutes, neverApplied));

    private void AddPreventive(IUnitOfWork uow, IEnumerable<RegisteredAnimal> animals)
    {
        var calendar = new PreventiveCalendar(uow, _today);
        foreach (var animal in animals)
            foreach (var (procedure, due, neverApplied) in calendar.DueFor(animal).Where(d => IsInWindow(d.Due)))
                Add(animal, FieldSources.Preventive, procedure.Id, FieldTaskType.Preventive, ShortName(procedure.Name), due,
                    animal is PoultryFlock ? Settings.PoultryFlockMinutes : MinutesFor(procedure.Type), neverApplied);
    }

    private int MinutesFor(ProcedureType type) => type switch
    {
        ProcedureType.Vaccine => Settings.VaccineMinutes, ProcedureType.Parasite => Settings.ParasiteMinutes, ProcedureType.Screening => Settings.ScreeningMinutes,
        ProcedureType.Care => Settings.CareMinutes, _ => Settings.CheckupMinutes
    };

    /// <summary>"Şap Aşısı (Büyükbaş)" yerine "Şap Aşısı"; tür zaten satırda yazar.</summary>
    private static string ShortName(string name) => Parentheses().Replace(name, "").Trim();

    [GeneratedRegex(@"\s*\([^)]*\)")]
    private static partial Regex Parentheses();

    private void AddReproduction(Dictionary<Guid, RegisteredAnimal> animals, IReadOnlyList<ReproductionTask> tasks)
    {
        foreach (var task in tasks.Where(t => t.Type == ReproductionTaskType.PregnancyCheck && IsInWindow(t.Date)))
            if (animals.TryGetValue(task.AnimalId, out var animal))
                Add(animal, FieldSources.Pregnancy, animal.Id, FieldTaskType.Reproduction, "Gebelik muayenesi", task.Date, Settings.PregnancyCheckMinutes);
        // Protokolde sıradaki adım yapılmadan sonraki plana girmez.
        foreach (var task in tasks.Where(t => t.Type == ReproductionTaskType.Protocol).GroupBy(t => t.AnimalId).Select(g => g.MinBy(t => t.Date)!))
            if (IsInWindow(task.Date) && animals.TryGetValue(task.AnimalId, out var animal))
                Add(animal, FieldSources.Protocol, task.ProtocolTaskId!.Value, FieldTaskType.Reproduction, task.Detail, task.Date, Settings.PregnancyCheckMinutes);
    }

    /// <summary>Operasyondan 10 (kısırlaştırmada 12) gün sonra kontrol; operasyondan sonra muayene girildiyse yapılmış sayılır.</summary>
    private void AddCheckups(IUnitOfWork uow, Dictionary<Guid, RegisteredAnimal> animals)
    {
        var since = _today.AddDays(-CheckupMaxLateDays - NeuteringCheckDays).ToDateTime(TimeOnly.MinValue);
        var surgeries = uow.Query<Surgery>().AsNoTracking().Where(s => s.Status == SurgeryStatus.Completed && s.Date >= since).ToList();
        var examined = uow.Query<Examination>().Where(e => e.Date >= since).Select(e => new { e.AnimalId, e.Date }).ToList().ToLookup(e => e.AnimalId, e => e.Date.Date);
        foreach (var surgery in surgeries)
        {
            var day = surgery.StartedAt ?? surgery.Date;
            var due = DateOnly.FromDateTime(day).AddDays(surgery.Type == SurgeryType.Neutering ? NeuteringCheckDays : SurgeryCheckDays);
            if (animals.TryGetValue(surgery.AnimalId, out var animal) && IsInWindow(due) && !examined[animal.Id].Any(d => d > day.Date))
                Add(animal, FieldSources.Checkup, surgery.Id, FieldTaskType.Appointment, $"Operasyon sonrası kontrol ({surgery.Type.Text()})", due, Settings.CheckupMinutes);
        }
    }

    /// <summary>Vadesi 60 günü geçmiş borcu olan müşteriye ilk işletmesinde bir ziyaret.</summary>
    private void AddCollections(IUnitOfWork uow)
    {
        var farms = _farms.Values.GroupBy(f => f.CustomerId).ToDictionary(g => g.Key, g => g.OrderBy(f => f.Name, StringComparer.Create(Formatting.Turkish, true)).First());
        var limit = _today.AddDays(-CollectionDays);
        foreach (var customer in uow.Query<AccountEntry>().AsNoTracking().ToList().GroupBy(e => e.CustomerId).Where(g => farms.ContainsKey(g.Key)))
        {
            if (customer.ToList().OpenDebts() is not [{ } oldest, ..] || oldest.Debt.Due() > limit) continue;
            Add(new FieldWork(FieldSources.Collection, customer.Key, farms[customer.Key].Id, null, null, null, FieldTaskType.Collection, "Gecikmiş tahsilat (60 günden eski)",
                oldest.Debt.Due(), DaysLate(oldest.Debt.Due()), Settings.CollectionMinutes));
        }
    }

    // --- İşletme bilgisi ---

    public Farm Farm(Guid id) => _farms[id];
    public RouteOptions Options => Settings.RouteOptions();
    public int TravelLimit => (int)(Veterinarian.DailyWorkMinutes * Settings.MaxTravelRatio);

    public BiosecurityClass BiosecurityOf(Guid farmId) =>
        _risks.TryGetValue(farmId, out var risk) ? RoutePlanner.Biosecurity(risk.Level, risk.Suspicion is not null) : BiosecurityClass.Clean;

    private int FixedMinutes(Guid farmId) => Settings.WorkMinutes(BiosecurityOf(farmId), 0);

    public RouteStop StopFor(Guid farmId, IEnumerable<FieldWork> tasks) =>
        new(farmId, _farms[farmId].Name, GeoPoint.Of(_farms[farmId]), FixedMinutes(farmId) + tasks.Sum(t => t.Minutes), BiosecurityOf(farmId));

    public PoolFarm FarmRow(Guid farmId, IReadOnlyList<FieldWork> tasks)
    {
        var (farm, risk) = (_farms[farmId], _risks.GetValueOrDefault(farmId));
        var level = risk?.Level ?? RiskLevel.NoData;
        var (late, upcoming) = (tasks.Max(t => t.DaysLate), tasks.Count(t => t.DueOn >= _date));
        var groups = tasks.Where(t => t.Group is not null).GroupBy(t => t.Group!.Value).OrderBy(g => g.Key)
            .Select(g => $"{g.Select(t => t.AnimalId).Distinct().Count()} {(g.Key == AnimalGroup.Poultry ? "kanatlı parti" : g.Key.Text().ToLower(Formatting.Turkish))}");
        return new PoolFarm(farmId, farm.Name, $"{farm.District} / {farm.Village}", string.Join(", ", groups), WorkText(tasks), StopFor(farmId, tasks).WorkMinutes, level, BiosecurityOf(farmId),
            RoutePlanner.Priority(late, _regions.GetValueOrDefault(farm.District.ToSearchKey()), level, upcoming), late, upcoming, string.Join(" · ", risk?.Reasons ?? []),
            tasks.OrderBy(t => t.Label).ThenBy(t => t.Animal).ToList());
    }

    public static string WorkText(IEnumerable<FieldWork> tasks) =>
        string.Join(", ", tasks.GroupBy(t => t.Label).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Count() == 1 ? g.Key : $"{g.Count()} × {g.Key}"));

    /// <summary>Bölünebilen parçalar: önce işletme düzeyindeki işler, sonra gecikmiş ve hastalık işareti olan hayvanlar.</summary>
    public List<List<FieldWork>> Units(IEnumerable<FieldWork> farmTasks)
    {
        var tasks = farmTasks.ToList();
        return tasks.Where(t => t.AnimalId is null).Select(t => new List<FieldWork> { t })
            .Concat(tasks.Where(t => t.AnimalId is not null).GroupBy(t => t.AnimalId!.Value).OrderByDescending(g => g.Any(t => t.DaysLate > 0))
                .ThenByDescending(g => _risk.AnimalSignals.GetValueOrDefault(g.Key)).ThenByDescending(g => g.Max(t => t.DaysLate)).ThenBy(g => g.First().Animal).Select(g => g.ToList())).ToList();
    }

    public RouteCandidate Candidate(Guid farmId, IReadOnlyList<FieldWork> tasks) =>
        new(StopFor(farmId, tasks), FarmRow(farmId, tasks).Priority, FixedMinutes(farmId), Units(tasks).Select(u => u.Sum(t => t.Minutes)).ToList());
}

internal static class FieldSettingsRules
{
    public static RouteOptions RouteOptions(this FieldSettings settings) =>
        new(new GeoPoint(settings.ClinicLatitude, settings.ClinicLongitude), settings.RoadCurveFactor, settings.AverageSpeedKmh);

    /// <summary>İşletmede geçecek süre: hazırlık, şüpheliyse ek biyogüvenlik ve işler.</summary>
    public static int WorkMinutes(this FieldSettings settings, BiosecurityClass biosecurity, int taskMinutes) =>
        settings.FarmPreparationMinutes + (biosecurity == BiosecurityClass.Suspicious ? settings.BiosecurityExtraMinutes : 0) + taskMinutes;
}
