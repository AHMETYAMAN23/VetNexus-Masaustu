namespace VetNexus.Business.Preventive;

/// <summary>Hayvanların koruyucu işlem takvimini hesaplar. Tanımları ve son uygulamaları bir kez okur.</summary>
internal sealed class PreventiveCalendar
{
    private sealed record Last(Guid Id, Guid AnimalId, Guid ProcedureId, DateTime Date, bool IsSkipped);

    private readonly DateOnly _today;
    private readonly ILookup<AnimalKind, (PreventiveProcedure Procedure, ScheduleRule Rule)> _procedures;
    private readonly ILookup<(Guid AnimalId, Guid ProcedureId), Last> _applications;
    private readonly ILookup<Guid, ReproductionRecord> _events;

    /// <param name="uow">Açık iş birimi.</param>
    /// <param name="today">Hesabın yapıldığı gün.</param>
    /// <param name="animalId">Tek hayvan için verilirse yalnız onun kayıtları okunur.</param>
    public PreventiveCalendar(IUnitOfWork uow, DateOnly today, Guid? animalId = null)
    {
        _today = today;
        _procedures = uow.Query<PreventiveProcedure>().AsNoTracking().Include(p => p.DefaultProduct).OrderBy(p => p.Name).ToList()
            .ToLookup(p => p.TargetKind, p => (p, ScheduleRule.For(p)));
        _applications = uow.Query<PreventiveApplication>().Where(a => animalId == null || a.AnimalId == animalId)
            .OrderByDescending(a => a.Date).Select(a => new Last(a.Id, a.AnimalId, a.ProcedureId, a.Date, a.IsSkipped)).ToList()
            .ToLookup(a => (a.AnimalId, a.ProcedureId));
        _events = uow.Query<ReproductionRecord>().AsNoTracking().Where(r => animalId == null || r.AnimalId == animalId).ToList().ToLookup(r => r.AnimalId);
    }

    /// <summary>İşletme ve sahip bilgisiyle hayvanlar; takvim ve borç bunlarla hesaplanır.</summary>
    public static IQueryable<RegisteredAnimal> Animals(IUnitOfWork uow) =>
        uow.Query<RegisteredAnimal>().AsNoTracking().Include(a => a.Farm!.Customer).Include(a => a.OwnerCustomer);

    /// <summary>Hayvana uygun ve sırası belli olan işlemler; uygulanmayacak diye işaretlenenler de döner.</summary>
    public IEnumerable<PreventiveRow> RowsFor(RegisteredAnimal animal)
    {
        foreach (var (procedure, rule) in _procedures[animal.Kind].Where(p => animal.Matches(p.Procedure, _today)))
        {
            var last = _applications[(animal.Id, procedure.Id)].FirstOrDefault();
            var skipped = last is { IsSkipped: true };
            DateOnly? lastDate = last is null || skipped ? null : DateOnly.FromDateTime(last.Date);
            var next = skipped ? null : rule.NextDate(new ScheduleContext(animal, lastDate, _today, [.. _events[animal.Id]]));
            if (next is null && !skipped) continue;
            yield return new PreventiveRow(animal.Id, procedure.Id, animal.Identity, animal.Kind, animal.Farm?.Name ?? animal.OwnerCustomer?.DisplayName ?? "",
                procedure.Name, procedure.Type, lastDate, next, next is { } date ? date.DayNumber - _today.DayNumber : 0, procedure.DefaultProduct?.Name,
                IsRisky(procedure.DefaultProduct, animal), skipped ? last!.Id : null);
        }
    }

    public IReadOnlyList<CampaignRow> Campaigns(IReadOnlyCollection<RegisteredAnimal> animals)
    {
        var rows = new List<CampaignRow>();
        foreach (var (procedure, rule) in _procedures.SelectMany(g => g).OrderBy(p => p.Procedure.Name, StringComparer.Create(Formatting.Turkish, false)))
        {
            if (rule is not CampaignRule campaign) continue;
            var (start, end) = campaign.LastStarted(_today);
            var targets = animals.Where(a => a.Kind == procedure.TargetKind && a.RegisteredOn <= end && a.Matches(procedure, _today))
                .Select(a => (Farm: a.Farm?.Name ?? "İşletmesiz", IsCovered: campaign.Covers(LastApplied(a.Id, procedure.Id), start))).ToList();
            var missing = targets.GroupBy(t => t.Farm).Select(g => new CampaignFarm(g.Key, g.Count(t => !t.IsCovered), g.Count()))
                .Where(f => f.Missing > 0).OrderByDescending(f => f.Missing).ThenBy(f => f.Farm).ToList();
            rows.Add(new CampaignRow(procedure.Id, procedure.Name, procedure.TargetKind, procedure.StartMonth ?? 1, procedure.EndMonth ?? 12, start, end,
                end >= _today, targets.Count, targets.Count(t => t.IsCovered), missing));
        }

        return rows;
    }

    private DateOnly? LastApplied(Guid animalId, Guid procedureId) =>
        _applications[(animalId, procedureId)].FirstOrDefault(a => !a.IsSkipped) is { } last ? DateOnly.FromDateTime(last.Date) : null;

    public static bool IsRisky(Product? product, RegisteredAnimal animal) => product is { ForbiddenInPregnancy: true } && animal is Animal { IsPregnant: true };
}
