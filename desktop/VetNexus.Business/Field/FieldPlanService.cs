using VetNexus.Business.Reproduction;

namespace VetNexus.Business.Field;

/// <summary>Saha günü planı: iş havuzu, otomatik seçim, temizden kirliye rota ve kayıtlı planlar.</summary>
public interface IFieldPlanService
{
    /// <summary>Sahaya çıkan veterinerler.</summary>
    IReadOnlyList<LookupItem> Veterinarians();

    /// <param name="veterinarianId">Planı yapılacak veteriner.</param>
    /// <param name="date">Plan günü.</param>
    /// <param name="extraFarms">Risk sayfasından eklenen işletmeler.</param>
    FieldPool Pool(Guid veterinarianId, DateOnly date, IReadOnlyCollection<Guid> extraFarms);

    /// <summary>Seçilen işlerin rotasını hesaplar; kaydetmez.</summary>
    Result<FieldRoute> Route(FieldRequest request);

    /// <summary>Günlük çalışma süresine göre işletme önerir.</summary>
    Result<FieldSuggestion> Suggest(Guid veterinarianId, DateOnly date, bool separateTour, IReadOnlyCollection<Guid> extraFarms);

    /// <summary>Günü uzak bir işletmeye ayırır.</summary>
    Result<FieldSuggestion> Dedicate(Guid veterinarianId, DateOnly date, Guid farmId);

    /// <summary>Planı kaydeder; veterinerin aynı günkü eski planının yerine geçer.</summary>
    Result<Guid> Save(FieldRequest request);
    IReadOnlyList<FieldPlanRow> Plans(DateOnly from, DateOnly to, Guid? veterinarianId = null);
    IReadOnlyList<FieldTaskRow> Tasks(Guid planId);
    Result SetStatus(IReadOnlyCollection<Guid> taskIds, FieldTaskStatus status);
    Result Delete(Guid planId);
}

internal sealed class FieldPlanService(ServiceContext context, IReproductionService reproduction) : ServiceBase(context), IFieldPlanService
{
    private const string NoVeterinarian = "Veteriner seçilmelidir.";

    public IReadOnlyList<LookupItem> Veterinarians() => Read(uow =>
        uow.Query<Veterinarian>().Where(v => v.WorksInField).OrderBy(v => v.FirstName).ThenBy(v => v.LastName).ToList().Select(v => new LookupItem(v.Id, v.FullName)).ToList());

    /// <summary>Havuzu kurup verilen işi yapar; veteriner yoksa hata döner.</summary>
    private Result<T> WithPool<T>(Guid? veterinarianId, DateOnly date, IReadOnlyCollection<Guid> extraFarms, Func<FieldTaskPool, Result<T>> action)
    {
        var tasks = reproduction.Board(Math.Max(0, date.DayNumber - Today.DayNumber + FieldTaskPool.DaysAfter)).Tasks;
        return Read(uow => uow.Query<Veterinarian>().AsNoTracking().Include(v => v.Leaves).FirstOrDefault(v => v.Id == veterinarianId) is { } vet
            ? action(new FieldTaskPool(uow, vet, date, Today, extraFarms, tasks)) : Result<T>.Fail(NoVeterinarian));
    }

    public FieldPool Pool(Guid veterinarianId, DateOnly date, IReadOnlyCollection<Guid> extraFarms)
    {
        var result = WithPool<FieldPool>(veterinarianId, date, extraFarms, pool => new FieldPool(pool.Veterinarian.DailyWorkMinutes,
            pool.Tasks.GroupBy(t => t.FarmId).Select(g => pool.FarmRow(g.Key, g.ToList())).OrderByDescending(f => f.Priority).ThenBy(f => f.Name).ToList(), pool.LeaveObstacle));
        return result.IsSuccess ? result.Value : new FieldPool(0, [], result.Message);
    }

    public Result<FieldRoute> Route(FieldRequest request)
    {
        var result = Plan(request);
        return result.IsSuccess ? result.Value.Route : Result<FieldRoute>.Fail(result.Message);
    }

    private sealed record Planned(FieldTaskPool Pool, ILookup<Guid, FieldWork> Tasks, FieldRoute Route);

    private Result<Planned> Plan(FieldRequest request)
    {
        var keys = request.Keys.ToHashSet();
        if (keys.Count == 0) return Result<Planned>.Fail("Plana eklenecek iş seçilmedi.");
        var prefix = FieldSources.Surveillance + ":";
        var surveillance = keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).Select(k => Guid.ParseExact(k.Split(':')[1], "N")).ToList();
        return WithPool<Planned>(request.VeterinarianId, request.Date, surveillance, pool =>
        {
            var chosen = pool.Tasks.Where(t => keys.Contains(t.Key)).ToLookup(t => t.FarmId);
            if (chosen.Count == 0) return Result<Planned>.Fail("Seçilen işler artık beklemiyor. Listeyi yenileyin.");
            var stops = chosen.Select(g => pool.StopFor(g.Key, g)).ToList();
            var order = request.Order?.Select((id, i) => (id, i)).DistinctBy(o => o.id).ToDictionary(o => o.id, o => o.i) ?? [];
            List<RouteStop> Sort(IEnumerable<RouteStop> list) => [.. list.Where(s => order.ContainsKey(s.FarmId)).OrderBy(s => order[s.FarmId]),
                .. RoutePlanner.Order(list.Where(s => !order.ContainsKey(s.FarmId)), pool.Options)];
            var later = request.SeparateTour ? stops.Where(s => s.Biosecurity == BiosecurityClass.Suspicious).ToList() : [];
            FieldTour Build(List<RouteStop> list, int tourNo) => Tour(pool, chosen, RoutePlanner.Measure(Sort(list), pool.Options), tourNo, request.IsDedicated);
            return new Planned(pool, chosen, new FieldRoute(Build(stops.Except(later).ToList(), 1), later.Count == 0 ? null : Build(later, 2)));
        });
    }

    private static FieldTour Tour(FieldTaskPool pool, ILookup<Guid, FieldWork> chosen, RouteResult route, int tourNo, bool isDedicated)
    {
        var (stops, clock, capacity) = (new List<FieldStop>(), pool.Settings.DayStart, pool.Veterinarian.DailyWorkMinutes);
        for (var i = 0; i < route.Stops.Count; i++)
        {
            var (stop, farm) = (route.Stops[i], pool.Farm(route.Stops[i].FarmId));
            var tasks = chosen[stop.FarmId].ToList();
            var keys = tasks.Select(t => t.Key).ToHashSet();
            var left = pool.Tasks.Where(t => t.FarmId == stop.FarmId && t.AnimalId is not null && !keys.Contains(t.Key)).Select(t => t.AnimalId).Distinct().Count();
            clock = clock.AddMinutes(route.LegMinutes[i]);
            stops.Add(new FieldStop(tourNo, i + 1, stop.FarmId, stop.Name, $"{farm.District} / {farm.Village}", stop.Biosecurity, tasks.Count, FieldTaskPool.WorkText(tasks), stop.WorkMinutes,
                Math.Round(route.LegKm[i], 1), route.LegMinutes[i], clock, left));
            clock = clock.AddMinutes(stop.WorkMinutes);
        }

        var warnings = new List<string>();
        if (route.TotalMinutes > capacity) warnings.Add($"Günlük çalışma süresi {(route.TotalMinutes - capacity).ToDuration()} aşılıyor; bazı işleri çıkarın.");
        if (!isDedicated && route.TravelMinutes > pool.TravelLimit)
            warnings.Add($"Yol süresi günün %{pool.Settings.MaxTravelRatio * 100:0} sınırını aşıyor; uzak işletmeleri başka güne bırakın.");
        if (RoutePlanner.OrderViolation(route.Stops) is { } index)
            warnings.Add($"{index + 1}. durak ({route.Stops[index].Name}) kendisinden riskli bir işletmeden sonra geliyor. Sıra temiz, izlemede, şüpheli olmalıdır.");
        if (route.Stops.Any(s => s.Biosecurity == BiosecurityClass.Suspicious)) warnings.Add(FieldText.BiosecurityChecklist);
        if (route.Stops.Where(s => s.Location is null).Select(s => s.Name).ToList() is { Count: > 0 } unknown) warnings.Add($"Konumu kayıtlı olmadığı için yolu hesaplanmayan: {string.Join(", ", unknown)}.");
        return new FieldTour(stops, Math.Round(route.TotalKm, 1), route.TravelMinutes, route.WorkMinutes, capacity, clock.AddMinutes(route.ReturnMinutes), warnings);
    }

    public Result<FieldSuggestion> Suggest(Guid veterinarianId, DateOnly date, bool separateTour, IReadOnlyCollection<Guid> extraFarms) =>
        WithPool<FieldSuggestion>(veterinarianId, date, extraFarms, pool =>
        {
            var tasks = pool.Tasks.ToLookup(t => t.FarmId);
            if (tasks.Count == 0) return Result<FieldSuggestion>.Fail("Bu tarih için bekleyen saha işi yok.");
            var candidates = tasks.Select(g => pool.Candidate(g.Key, g.ToList())).ToList();
            var capacity = pool.Veterinarian.DailyWorkMinutes;
            RouteSelection Select(Func<RouteCandidate, bool> filter) => RoutePlanner.Select(candidates.Where(filter), capacity, pool.TravelLimit, pool.Options);
            var main = Select(c => !separateTour || c.Stop.Biosecurity != BiosecurityClass.Suspicious);
            var separate = separateTour ? Select(c => c.Stop.Biosecurity == BiosecurityClass.Suspicious) : null;
            var far = RoutePlanner.TooFar(candidates, main.Route, pool.TravelLimit, pool.Options)
                .Where(s => separate is null || separate.Route.Stops.All(r => r.FarmId != s.FarmId)).Select(s => new LookupItem(s.FarmId, s.Name)).ToList();
            var (split, left) = (main.TakenUnits.Count + (separate?.TakenUnits.Count ?? 0), main.LeftOut + (separate?.LeftOut ?? 0));
            var text = "Önceliği en yüksek işletmeden başlanıp süreye göre en verimli işletmeler eklendi."
                + (split > 0 ? $" {split} işletmenin işi güne sığmadı, kalan hayvanlar bekliyor." : "") + (left > 0 ? $" {left} işletme başka güne kaldı." : "")
                + (far.Count > 0 ? $" Uzak ama öncelikli: {string.Join(", ", far.Select(f => f.Text))}; ayrı gün planlayın." : "");
            return Suggestion(pool, tasks, main, separate, text, far, isDedicated: false);
        });

    public Result<FieldSuggestion> Dedicate(Guid veterinarianId, DateOnly date, Guid farmId) => WithPool<FieldSuggestion>(veterinarianId, date, [], pool =>
    {
        var tasks = pool.Tasks.ToLookup(t => t.FarmId);
        if (!tasks.Contains(farmId)) return Result<FieldSuggestion>.Fail("Bu işletmenin bu tarihte bekleyen saha işi yok.");
        var candidates = tasks.Select(g => pool.Candidate(g.Key, g.ToList())).ToList();
        var selection = RoutePlanner.Dedicate(candidates.First(c => c.Stop.FarmId == farmId), candidates, pool.Veterinarian.DailyWorkMinutes, pool.Options);
        if (selection.Route.Stops.Count == 0) return Result<FieldSuggestion>.Fail("Bu işletmeye gidip dönmek günlük çalışma süresine sığmıyor.");
        return Suggestion(pool, tasks, selection, null, $"Gün {pool.Farm(farmId).Name} için ayrıldı; yalnız yol üstündeki ya da {RoutePlanner.NearbyKm:0} km yakınındaki işletmeler eklendi. "
            + "Yol sınırı uygulanmadı.", [], isDedicated: true);
    });

    private static FieldSuggestion Suggestion(FieldTaskPool pool, ILookup<Guid, FieldWork> tasks, RouteSelection main, RouteSelection? separate, string text, IReadOnlyList<LookupItem> far,
        bool isDedicated)
    {
        IEnumerable<FieldWork> Taken(RouteSelection s) => s.Route.Stops.SelectMany(stop =>
            s.TakenUnits.TryGetValue(stop.FarmId, out var units) ? pool.Units(tasks[stop.FarmId]).Take(units).SelectMany(u => u) : tasks[stop.FarmId]);
        var chosen = Taken(main).Concat(separate is null ? [] : Taken(separate)).ToLookup(t => t.FarmId);
        var route = new FieldRoute(Tour(pool, chosen, main.Route, 1, isDedicated), separate is { Route.Stops.Count: > 0 } ? Tour(pool, chosen, separate.Route, 2, isDedicated) : null);
        return new FieldSuggestion(chosen.SelectMany(g => g).Select(t => t.Key).ToList(), route, text, far, isDedicated);
    }

    // --- Kayıtlı planlar ---

    public Result<Guid> Save(FieldRequest request)
    {
        if (request.Date < Today) return new Validator().Check(false, nameof(request.Date), "Geçmiş bir güne saha planı yapılamaz.").Fail<Guid>();
        var result = Plan(request);
        if (!result.IsSuccess) return Result<Guid>.Fail(result.Message);
        var (pool, tasks, route) = result.Value;
        if (pool.LeaveObstacle is { } leave) return Result<Guid>.Fail(leave);
        return Write<Guid>(Permission.EditRecords, uow =>
        {
            var plan = uow.Query<FieldPlan>().Include(p => p.Tasks).FirstOrDefault(p => p.VeterinarianId == request.VeterinarianId && p.Date == request.Date);
            if (plan?.Tasks.Any(t => t.Status == FieldTaskStatus.Completed) == true) return Result<Guid>.Fail("Bu günün planındaki işlerden yapılanlar var; plan yeniden kurulamaz.");
            if (plan is null) uow.Add(plan = new FieldPlan { VeterinarianId = pool.Veterinarian.Id, Date = request.Date });
            else uow.Repository<FieldTask>().RemoveRange(plan.Tasks.ToList());
            (plan.SeparateSuspiciousTour, plan.TotalKm) = (request.SeparateTour, (decimal)(route.Main.TotalKm + (route.Separate?.TotalKm ?? 0)));
            plan.TotalMinutes = route.Main.TotalMinutes + (route.Separate?.TotalMinutes ?? 0);
            foreach (var stop in route.Stops)
                foreach (var task in tasks[stop.FarmId])
                    uow.Add(new FieldTask
                    {
                        FieldPlanId = plan.Id, FarmId = stop.FarmId, Type = task.Type, SourceType = task.Source, SourceId = task.SourceId, AnimalId = task.AnimalId,
                        Priority = task.DaysLate > 0 ? 1 : task.DueOn == Today ? 2 : 3, Order = stop.Order, TourNo = stop.TourNo, EstimatedMinutes = task.Minutes,
                        Biosecurity = stop.Biosecurity, Description = task.Animal is null ? task.Label : $"{task.Label} — {task.Animal}"
                    });
            return plan.Id;
        });
    }

    public IReadOnlyList<FieldPlanRow> Plans(DateOnly from, DateOnly to, Guid? veterinarianId) => Read(uow =>
        uow.QueryAll<FieldPlan>().Where(p => !p.IsDeleted && p.Date >= from && p.Date <= to && (veterinarianId == null || p.VeterinarianId == veterinarianId)).OrderByDescending(p => p.Date)
            .Select(p => new
            {
                p.Id, p.Date, p.VeterinarianId, p.Veterinarian.FirstName, p.Veterinarian.LastName, Farms = p.Tasks.Select(t => t.FarmId).Distinct().Count(), Tasks = p.Tasks.Count,
                Done = p.Tasks.Count(t => t.Status == FieldTaskStatus.Completed), p.TotalKm, p.TotalMinutes
            }).ToList().Select(p => new FieldPlanRow(p.Id, p.Date, p.VeterinarianId, $"{p.FirstName} {p.LastName}", p.Farms, p.Tasks, p.Done, p.TotalKm, p.TotalMinutes)).ToList());

    public IReadOnlyList<FieldTaskRow> Tasks(Guid planId) => Read(uow =>
        uow.QueryAll<FieldTask>().Where(t => t.FieldPlanId == planId).OrderBy(t => t.TourNo).ThenBy(t => t.Order).ThenBy(t => t.Description)
            .Select(t => new { t.Id, t.TourNo, t.Order, t.Farm.Name, t.Farm.District, t.Farm.Village, t.Description, t.Biosecurity, t.Status }).ToList()
            .Select(t => new FieldTaskRow(t.Id, t.TourNo, t.Order, t.Name, $"{t.District} / {t.Village}", t.Description ?? "", t.Biosecurity, t.Status)).ToList());

    public Result SetStatus(IReadOnlyCollection<Guid> taskIds, FieldTaskStatus status) => Write(Permission.EditRecords, uow =>
    {
        var tasks = uow.Query<FieldTask>().Where(t => taskIds.Contains(t.Id)).ToList();
        if (tasks.Count == 0) return Result.Fail("Önce listeden iş seçin.");
        foreach (var task in tasks) task.Status = status;
        return Result.Ok($"{tasks.Count} iş \"{status.Text()}\" olarak işaretlendi.");
    });

    public Result Delete(Guid planId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Query<FieldPlan>().Include(p => p.Tasks).FirstOrDefault(p => p.Id == planId) is not { } plan) return Result.Fail(NotFound);
        uow.Repository<FieldTask>().RemoveRange(plan.Tasks.ToList());
        uow.Remove(plan);
        return Result.Ok("Saha planı silindi; işleri yeniden planlanabilir.");
    });
}
