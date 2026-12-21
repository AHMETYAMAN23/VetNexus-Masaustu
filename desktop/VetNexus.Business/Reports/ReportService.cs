using VetNexus.Business.Clinic;
using VetNexus.Business.Field;
using VetNexus.Business.Finance;
using VetNexus.Business.Laboratory;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Reports;

/// <summary>Yazdırılabilir belgelerin içeriğini kayıtlardan hazırlar. Çizimi ve PDF'i ekran katmanı yapar.</summary>
public interface IReportService
{
    Result<ReportDocument> Statement(Guid customerId, DateOnly from, DateOnly to);
    Result<ReportDocument> Aging();
    Result<ReportDocument> Receipt(Guid paymentId);
    Result<ReportDocument> DayEnd(DateOnly day);
    Result<ReportDocument> Performance(DateOnly from, DateOnly to);
    Result<ReportDocument> Stewardship();
    Result<ReportDocument> FarmHealth(Guid farmId, DateOnly from, DateOnly to);
    Result<ReportDocument> MilkBan(Guid? farmId = null);
    Result<ReportDocument> Slaughter(DateOnly day, Guid? farmId = null);
    Result<ReportDocument> FieldList(Guid planId);
    Result<ReportDocument> Prescription(Guid treatmentId);

    /// <summary>Yalnız imzalanmış onam basılır.</summary>
    Result<ReportDocument> Consent(ConsentType type, Guid sourceId);

    /// <summary>Yalnız veterinerin onayladığı talimat basılır.</summary>
    Result<ReportDocument> Discharge(Guid hospitalizationId);
    Result<ReportDocument> VaccinationCard(Guid animalId);
    Result<ReportDocument> LabResult(LabResultRow row);
}

internal sealed class ReportService(
    ServiceContext context, IAccountService accounts, ICashService cash, IWithdrawalService withdrawals, IConsentService consents, IDischargeService discharges, IAntibiogramService antibiograms,
    IPreventiveService preventive)
    : ServiceBase(context), IReportService
{
    private const string InvalidRange = "Bitiş tarihi başlangıçtan önce olamaz.", AllFarms = "Bütün işletmeler";

    private static ReportDocument Build(ClinicReport report) => report.Build();
    private static Result<ReportDocument> Fail(string message) => Result<ReportDocument>.Fail(message);

    // --- Finans ---

    public Result<ReportDocument> Statement(Guid customerId, DateOnly from, DateOnly to)
    {
        if (to < from) return Fail(InvalidRange);
        var account = accounts.GetAccount(customerId);
        return account.IsSuccess ? Build(new StatementReport(account.Value, from, to)) : Fail(account.Message);
    }

    public Result<ReportDocument> Aging() => Read<Result<ReportDocument>>(uow =>
    {
        var names = uow.QueryAll<Customer>().AsNoTracking().ToList().ToDictionary(c => c.Id, c => c.DisplayName);
        var rows = uow.Query<AccountEntry>().AsNoTracking().ToList().GroupBy(e => e.CustomerId)
            .Select(g => (Customer: names.GetValueOrDefault(g.Key, ""), Buckets: g.ToList().Aging(Today))).Where(r => r.Buckets.Any(b => b.Amount > 0))
            .OrderByDescending(r => r.Buckets.Sum(b => b.Amount)).ToList();
        return Build(new AgingReport(rows, Today));
    });

    public Result<ReportDocument> Receipt(Guid paymentId)
    {
        var receipt = accounts.GetReceipt(paymentId);
        return receipt.IsSuccess ? Build(new ReceiptReport(receipt.Value)) : Fail(receipt.Message);
    }

    public Result<ReportDocument> DayEnd(DateOnly day) => Build(new DayEndReport(cash.Report(day)));

    // --- İşletme ve saha ---

    public Result<ReportDocument> MilkBan(Guid? farmId) =>
        Build(new MilkBanReport(FarmName(farmId), withdrawals.Calendar(farmId).Active.Where(r => r.Ends.Milk is not null).OrderBy(r => r.Ends.Milk).ThenBy(r => r.Animal).ToList(), Today));

    public Result<ReportDocument> Slaughter(DateOnly day, Guid? farmId) => Build(new SlaughterReport(FarmName(farmId), withdrawals.SlaughterCheck(day, farmId), day));

    private string FarmName(Guid? farmId) => Read(uow => uow.Find<Farm>(farmId)?.Name) ?? AllFarms;

    public Result<ReportDocument> Stewardship() => Build(new StewardshipReport(antibiograms.Scores(), Today));

    public Result<ReportDocument> FarmHealth(Guid farmId, DateOnly from, DateOnly to)
    {
        if (to < from) return Fail(InvalidRange);
        var health = Read(uow => HealthOf(uow, farmId, from, to));
        if (health is null) return Fail(NotFound);
        var overdue = preventive.List(new PreventiveFilter { FarmId = farmId, Status = PreventiveStatus.Overdue }).Rows;
        return Build(new FarmHealthReport(health, overdue, withdrawals.Calendar(farmId).Active, antibiograms.Scores().FirstOrDefault(s => s.FarmId == farmId), from, to));
    }

    private static FarmHealth? HealthOf(IUnitOfWork uow, Guid farmId, DateOnly from, DateOnly to)
    {
        var farm = uow.Query<Farm>().AsNoTracking().Include(f => f.Customer).Include(f => f.ResponsibleVeterinarian).FirstOrDefault(f => f.Id == farmId);
        if (farm is null) return null;
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        // Dönem içinde satılan ya da ölen hayvanların kayıtları da sayılır.
        var animals = uow.QueryAll<RegisteredAnimal>().AsNoTracking().Where(a => a.FarmId == farmId).ToList();
        var ids = animals.Select(a => a.Id).ToList();
        var examinations = uow.Query<Examination>().Where(e => ids.Contains(e.AnimalId) && e.Date >= start && e.Date < end).Select(e => new { e.AnimalId, e.Diagnosis }).ToList();
        var treatments = uow.Query<Treatment>().Where(t => ids.Contains(t.AnimalId) && t.StartsOn >= from && t.StartsOn <= to).Select(t => new { t.AnimalId, t.Diagnosis }).ToList();
        var diagnoses = examinations.Concat(treatments).Where(d => d.Diagnosis != "").GroupBy(d => d.Diagnosis.Trim().ToSearchKey())
            .Select(g => (Diagnosis: g.First().Diagnosis.Trim(), Animals: g.Select(d => d.AnimalId).Distinct().Count())).OrderByDescending(d => d.Animals).ThenBy(d => d.Diagnosis).ToList();
        var deaths = animals.Count(a => a is not PoultryFlock && a.ExitReason == ExitReason.Death && a.ExitedOn >= from && a.ExitedOn <= to)
            + uow.Query<PoultryDeath>().Where(d => ids.Contains(d.FlockId) && d.Date >= from && d.Date <= to).Sum(d => d.Count);
        return new FarmHealth(farm, animals.Where(a => !a.IsDeleted && a.ExitedOn is null).Sum(a => a.HeadCount), examinations.Count, treatments.Count,
            uow.Query<Surgery>().Count(s => ids.Contains(s.AnimalId) && s.Status == SurgeryStatus.Completed && s.Date >= start && s.Date < end),
            uow.Query<PreventiveApplication>().Count(a => ids.Contains(a.AnimalId) && !a.IsSkipped && a.Date >= start && a.Date < end),
            uow.Query<TestResult>().Count(t => ids.Contains(t.AnimalId) && t.IsPositive == true && t.Date >= start && t.Date < end), deaths, diagnoses);
    }

    public Result<ReportDocument> FieldList(Guid planId) => Read(uow =>
    {
        var plan = uow.Query<FieldPlan>().AsNoTracking().Include(p => p.Veterinarian).Include(p => p.Tasks).ThenInclude(t => t.Farm).FirstOrDefault(p => p.Id == planId);
        if (plan is null) return Fail(NotFound);
        var settings = uow.Query<FieldSettings>().AsNoTracking().FirstOrDefault() ?? new FieldSettings();
        var tours = plan.Tasks.GroupBy(t => t.TourNo).OrderBy(g => g.Key).Select(g => (g.Key == 1 ? "Ana tur" : "Ayrı tur: şüpheli işletmeler", SavedTour(plan, g, settings))).ToList();
        return Build(new FieldListReport(plan, tours));
    });

    /// <summary>Kayıtlı planın turunu saklanan sırayla yeniden ölçer; sıra ve işler değişmez.</summary>
    private static FieldTour SavedTour(FieldPlan plan, IGrouping<int, FieldTask> tasks, FieldSettings settings)
    {
        var farms = tasks.GroupBy(t => t.FarmId).OrderBy(g => g.Min(t => t.Order)).ToList();
        var route = RoutePlanner.Measure(farms.Select(g => new RouteStop(g.Key, g.First().Farm.Name, GeoPoint.Of(g.First().Farm),
            settings.WorkMinutes(g.Max(t => t.Biosecurity), g.Sum(t => t.EstimatedMinutes)), g.Max(t => t.Biosecurity))).ToList(), settings.RouteOptions());
        var (stops, clock) = (new List<FieldStop>(), settings.DayStart);
        foreach (var (farm, i) in farms.Select((f, i) => (f, i)))
        {
            var stop = route.Stops[i];
            clock = clock.AddMinutes(route.LegMinutes[i]);
            stops.Add(new FieldStop(tasks.Key, i + 1, farm.Key, stop.Name, $"{farm.First().Farm.District} / {farm.First().Farm.Village}", stop.Biosecurity, farm.Count(),
                FieldTaskText.Summarize(farm.Select(t => t.Description ?? "")), stop.WorkMinutes, Math.Round(route.LegKm[i], 1), route.LegMinutes[i], clock, 0));
            clock = clock.AddMinutes(stop.WorkMinutes);
        }

        return new FieldTour(stops, Math.Round(route.TotalKm, 1), route.TravelMinutes, route.WorkMinutes, plan.Veterinarian.DailyWorkMinutes, clock.AddMinutes(route.ReturnMinutes), []);
    }

    public Result<ReportDocument> Performance(DateOnly from, DateOnly to) => to < from ? Fail(InvalidRange) : Read<Result<ReportDocument>>(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        static Dictionary<Guid, int> Counts(IQueryable<Guid> ids) => ids.GroupBy(id => id).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key, g => g.Count);
        var examinations = Counts(uow.Query<Examination>().Where(e => e.Date >= start && e.Date < end).Select(e => e.VeterinarianId));
        var treatments = Counts(uow.Query<Treatment>().Where(t => t.StartsOn >= from && t.StartsOn <= to).Select(t => t.VeterinarianId));
        var surgeries = Counts(uow.Query<Surgery>().Where(s => s.Date >= start && s.Date < end && s.Status == SurgeryStatus.Completed).Select(s => s.VeterinarianId));
        var applications = Counts(uow.Query<PreventiveApplication>().Where(a => !a.IsSkipped && a.Date >= start && a.Date < end).Select(a => a.VeterinarianId));
        var fieldTasks = Counts(uow.Query<FieldTask>().Where(t => !t.FieldPlan.IsDeleted && t.Status == FieldTaskStatus.Completed && t.FieldPlan.Date >= from && t.FieldPlan.Date <= to)
            .Select(t => t.FieldPlan.VeterinarianId));
        // İptal, dönemden sonra da yapılmış olabilir; geçerli hareketler bu yüzden bütün kayıtlardan bulunur.
        var revenues = uow.Query<AccountEntry>().AsNoTracking().ToList().Valid().Where(e => e.Type == EntryType.Debt && e.VeterinarianId is not null && e.Day() >= from && e.Day() <= to)
            .GroupBy(e => e.VeterinarianId!.Value).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        var rows = uow.QueryAll<Veterinarian>().AsNoTracking().ToList()
            .Where(v => !v.IsDeleted || examinations.ContainsKey(v.Id) || treatments.ContainsKey(v.Id) || surgeries.ContainsKey(v.Id) || applications.ContainsKey(v.Id) || revenues.ContainsKey(v.Id))
            .Select(v => new PerformanceRow(v.FullName, examinations.GetValueOrDefault(v.Id), treatments.GetValueOrDefault(v.Id), surgeries.GetValueOrDefault(v.Id),
                applications.GetValueOrDefault(v.Id), fieldTasks.GetValueOrDefault(v.Id), revenues.GetValueOrDefault(v.Id)))
            .OrderByDescending(r => r.Revenue).ThenBy(r => r.Veterinarian).ToList();
        return Build(new PerformanceReport(rows, from, to));
    });

    // --- Hayvan ---

    public Result<ReportDocument> Prescription(Guid treatmentId) => Read(uow =>
    {
        var treatment = uow.Query<Treatment>().AsNoTracking().Include(t => t.StockItem).Include(t => t.Veterinarian).Include(t => t.Animal.OwnerCustomer).Include(t => t.Animal.Farm!.Customer)
            .FirstOrDefault(t => t.Id == treatmentId);
        return treatment is null ? Fail(NotFound) : Build(new PrescriptionReport(treatment, treatment.Animal.PayingCustomer()?.DisplayName ?? ""));
    });

    public Result<ReportDocument> Consent(ConsentType type, Guid sourceId)
    {
        var view = consents.Get(type, sourceId);
        if (!view.IsSuccess) return Fail(view.Message);
        return view.Value.IsSigned ? Build(new ConsentReport(view.Value)) : Fail("Onam formu henüz imzalanmadı. Önce formu imzalatın.");
    }

    public Result<ReportDocument> Discharge(Guid hospitalizationId)
    {
        var view = discharges.Get(hospitalizationId);
        if (!view.IsSuccess) return Fail(view.Message);
        if (view.Value is not { IsApproved: true } approved) return Fail("Talimat henüz onaylanmadı. Yalnız veterinerin onayladığı talimat yazdırılır.");
        return Read(uow => uow.Find<Hospitalization>(hospitalizationId) is { } stay ? Build(new DischargeReport(approved, stay)) : Fail(NotFound));
    }

    public Result<ReportDocument> VaccinationCard(Guid animalId) => Read(uow =>
    {
        if (PreventiveCalendar.Animals(uow, includePassive: true).FirstOrDefault(a => a.Id == animalId) is not { } animal) return Fail(NotFound);
        var applications = uow.Query<PreventiveApplication>().AsNoTracking().Include(a => a.Procedure).Include(a => a.Product).Include(a => a.Veterinarian)
            .Where(a => a.AnimalId == animalId && !a.IsSkipped).OrderByDescending(a => a.Date).ToList();
        var breed = animal is ExoticAnimal exotic ? uow.Find<ExoticSpecies>(exotic.SpeciesId)?.Name : uow.Find<Breed>(animal.BreedId)?.Name;
        return Build(new VaccinationCardReport(animal, breed, animal.PayingCustomer()?.DisplayName ?? "", applications, Today));
    });

    public Result<ReportDocument> LabResult(LabResultRow row) => Build(new LabReport(row));
}
