using VetNexus.Business.Clinic;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Reproduction;

public enum ReproductionTaskType
{
    [System.ComponentModel.Description("Doğum bekleniyor")] Birth,
    [System.ComponentModel.Description("Gebelik muayenesi")] PregnancyCheck,
    [System.ComponentModel.Description("Kuruya ayırma")] DryOff,
    [System.ComponentModel.Description("Protokol adımı")] Protocol
}

/// <param name="ProtocolTaskId">Yalnız protokol işlerinde dolu.</param>
/// <param name="IsInsemination">Protokol adımı tohumlamaysa tohumlama kaydıyla tamamlanır.</param>
public sealed record ReproductionTask(
    ReproductionTaskType Type, DateOnly Date, int DaysLeft, Guid AnimalId, string Animal, AnimalKind Kind, string Owner, string Detail, Guid? ProtocolTaskId = null,
    bool IsInsemination = false);

public sealed record RepeatBreederRow(Guid AnimalId, string Animal, AnimalKind Kind, string Owner, int Failures, DateOnly LastInsemination);

public sealed record ReproductionBoard(IReadOnlyList<ReproductionTask> Tasks, IReadOnlyList<RepeatBreederRow> RepeatBreeders, decimal? PregnancyRate);

public sealed record ReproductionEventForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public ReproductionEventType Event { get; init; }
    public DateOnly Date { get; init; }
    public PregnancyResult? Result { get; init; }

    /// <summary>Kaydı olmayan aşımda gebelik muayenesinde elle girilir; tohumlama varsa hesaplanır.</summary>
    public DateOnly? ExpectedBirthDate { get; init; }
    public int? OffspringCount { get; init; }
    public BirthEase? BirthEase { get; init; }
    public string? Note { get; init; }
}

/// <summary>Kuruya ayırma; ilaç seçilirse tedavi kaydı aynı işlemde oluşur.</summary>
public sealed record DryOffForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateOnly Date { get; init; }
    public Guid? StockItemId { get; init; }
    public decimal Dose { get; init; } = 1;

    /// <summary>İlaç verilen meme lobu sayısı.</summary>
    public int Quarters { get; init; } = 4;
}

public sealed record ReproductionRow(
    Guid Id, DateOnly Date, string Animal, AnimalKind Kind, string Owner, ReproductionEventType Event, string Detail, string Outcome, string Veterinarian, string? Note);

public sealed record TimelineRow(DateOnly Date, string Event, string Detail, bool IsPlanned)
{
    public string Status => IsPlanned ? "Bekleniyor" : "";
}

/// <param name="Group">Boğa, tohumlayan ya da tohumlama sırası.</param>
public sealed record InseminationRate(string Group, string Name, int Total, int Concluded, int Pregnant)
{
    public decimal? Rate => Concluded == 0 ? null : 100m * Pregnant / Concluded;
}

public sealed record InseminationStatistics(InseminationRate Overall, InseminationRate First, int? CalvingInterval, IReadOnlyList<InseminationRate> Rows)
{
    public decimal? PerPregnancy => Overall.Pregnant == 0 ? null : (decimal)Overall.Concluded / Overall.Pregnant;
}

/// <summary>Üreme olayları, bekleyen işler ve gebelik istatistikleri. Tohumlama <see cref="IInseminationService"/>'tedir.</summary>
public interface IReproductionService
{
    /// <summary>Bugüne kadar gecikmiş ve önümüzdeki günlerde yapılacak üreme işleri.</summary>
    ReproductionBoard Board(int daysAhead = 7);
    IReadOnlyList<ReproductionRow> List(DateOnly from, DateOnly to, string? search = null);

    /// <summary>Üreme olayı kaydedilebilecek dişiler.</summary>
    IReadOnlyList<LookupItem> Females();

    /// <summary>Hayvanın geçmiş olayları ve beklenen tarihleri.</summary>
    IReadOnlyList<TimelineRow> Timeline(Guid animalId);
    InseminationStatistics Statistics(DateOnly from, DateOnly to, Guid? farmId = null);

    /// <summary>Kızgınlık, gebelik muayenesi, düşük ve doğum kaydı; hayvanın üreme durumunu günceller.</summary>
    Result<Guid> Save(ReproductionEventForm form);

    /// <summary>Kuruya ayrılabilecek gebe inekler.</summary>
    IReadOnlyList<LookupItem> DryOffCandidates();
    IReadOnlyList<MedicineOption> DryOffMedicines();
    Result<Guid> DryOff(DryOffForm form);

    /// <summary>Hayvanın son üreme kaydını siler ve durumunu bir önceki kayda göre geri alır.</summary>
    Result Delete(Guid id);
}

internal sealed class ReproductionService(ServiceContext context) : ServiceBase(context), IReproductionService
{
    public const string DryOffDiagnosis = "Kuru dönem tedavisi";
    private const int StatisticsDays = 365;

    public ReproductionBoard Board(int daysAhead) => Read(uow =>
    {
        var limit = Today.AddDays(daysAhead);
        var animals = PreventiveCalendar.Animals(uow).OfType<Animal>().Where(a => a.Sex == Sex.Female).ToList().Where(a => a.BreedingObstacle() is null).ToDictionary(a => a.Id);
        var parameters = uow.Query<ReproductionParameter>().ToDictionary(p => p.Kind);
        var records = uow.Query<ReproductionRecord>().AsNoTracking().ToList().Where(r => animals.ContainsKey(r.AnimalId)).ToLookup(r => r.AnimalId);
        var tasks = new List<ReproductionTask>();
        void Task(ReproductionTaskType type, DateOnly date, Animal animal, string detail, Guid? protocolTask = null, bool isInsemination = false)
        {
            if (date <= limit)
                tasks.Add(new ReproductionTask(type, date, date.DayNumber - Today.DayNumber, animal.Id, animal.Identity, animal.Kind, OwnerOf(animal), detail, protocolTask, isInsemination));
        }

        foreach (var animal in animals.Values)
        {
            parameters.TryGetValue(animal.Kind, out var parameter);
            if (animal is { IsPregnant: true, ExpectedBirthDate: { } birth })
            {
                Task(ReproductionTaskType.Birth, birth, animal, $"Beklenen doğum {birth.ToText()}");
                if (animal is Cattle cow && cow.DryOffObstacle(Today) is null && parameter is not null)
                    Task(ReproductionTaskType.DryOff, birth.AddDays(-parameter.DryOffDays), animal, $"Doğumdan {parameter.DryOffDays} gün önce; laktasyon {cow.LactationNo}");
            }

            if (animal.ReproductiveStatus == ReproductiveStatus.Inseminated && parameter is not null
                && LastInsemination(records[animal.Id]) is { } last)
                Task(ReproductionTaskType.PregnancyCheck, last.Date.AddDays(parameter.CheckMinDays), animal,
                    $"Tohumlama {last.Date.ToText()}; en geç {last.Date.AddDays(parameter.CheckMaxDays).ToText()}");
        }

        foreach (var step in uow.Query<SyncProtocolTask>().AsNoTracking().Include(t => t.Run).Include(t => t.StockItem).Where(t => !t.IsCompleted && t.Date <= limit).ToList())
            if (animals.TryGetValue(step.Run.AnimalId, out var animal))
                Task(ReproductionTaskType.Protocol, step.Date, animal, $"{step.Run.ProtocolName}: {step.Description}"
                    + (step.StockItem is { } medicine ? $" ({medicine.Name}, {step.Dose.ToAmount(medicine.Unit)})" : ""), step.Id, step.IsInsemination);

        var repeaters = records.Select(g => (Animal: animals[g.Key], Failures: InseminationRules.ConsecutiveFailures(g), Last: LastInsemination(g)))
            .Where(r => r.Failures >= InseminationRules.RepeatBreederThreshold && !r.Animal.IsPregnant)
            .Select(r => new RepeatBreederRow(r.Animal.Id, r.Animal.Identity, r.Animal.Kind, OwnerOf(r.Animal), r.Failures, r.Last!.Date)).OrderByDescending(r => r.Failures).ToList();
        return new ReproductionBoard(tasks.OrderBy(t => t.Date).ThenBy(t => t.Animal).ToList(), repeaters, Calculate(uow, Today.AddDays(-StatisticsDays), Today, null).Overall.Rate);
    });

    private static string OwnerOf(RegisteredAnimal animal) => animal.Farm?.Name ?? animal.OwnerCustomer?.DisplayName ?? "";

    private static ReproductionRecord? LastInsemination(IEnumerable<ReproductionRecord> records) =>
        InseminationRules.Ordered(records).LastOrDefault(r => r.Event == ReproductionEventType.Insemination);

    public IReadOnlyList<ReproductionRow> List(DateOnly from, DateOnly to, string? search) => Read(uow =>
    {
        // Sonuç sonraki kayda bağlı olduğundan, aralıkta kaydı olan hayvanın bütün kayıtları okunur.
        var animals = uow.Query<ReproductionRecord>().Where(r => r.Date >= from && r.Date <= to).Select(r => r.AnimalId).Distinct();
        var all = Details(uow).Where(r => animals.Contains(r.AnimalId)).ToList();
        var outcomes = all.GroupBy(r => r.AnimalId).SelectMany(g => InseminationRules.Outcomes(g)).ToDictionary();
        return all.Where(r => r.Date >= from && r.Date <= to).OrderByDescending(r => r.Date).ThenByDescending(r => r.CreatedAt)
            .Select(r => new ReproductionRow(r.Id, r.Date, r.Animal.Identity, r.Animal.Kind, OwnerOf(r.Animal), r.Event, Describe(r),
                outcomes.TryGetValue(r.Id, out var outcome) ? outcome.Text() : r.Result?.Text() ?? "", r.Veterinarian.FullName, r.Note))
            .Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Owner.Matches(search) || r.Detail.Matches(search)).ToList();
    });

    private static IQueryable<ReproductionRecord> Details(IUnitOfWork uow) => uow.Query<ReproductionRecord>().AsNoTracking().Include(r => r.Animal.Farm)
        .Include(r => r.Animal.OwnerCustomer).Include(r => r.Veterinarian).Include(r => r.Bull).Include(r => r.StockBatch).Include(r => r.Inseminator);

    private static string Describe(ReproductionRecord r) => string.Join(" · ", new[]
    {
        r.Method?.Text(), r.InseminationOrder is { } order ? $"{order}. tohumlama" : null, r.Bull?.Name ?? r.SemenInfo, r.StockBatch is { } batch ? $"lot {batch.LotNo}" : null,
        r.Inseminator is { } inseminator ? $"tohumlayan {inseminator.FullName}" : null, r.EstrusAt is { } estrus ? $"kızgınlık {estrus.ToText()}" : null,
        r.OffspringCount is { } count ? $"{count} yavru" : null, r.BirthEase?.Text()
    }.OfType<string>());

    public IReadOnlyList<LookupItem> Females() => Read(uow => PreventiveCalendar.Animals(uow).OfType<Animal>().Where(a => a.Sex == Sex.Female).ToList()
        .Where(a => a.BreedingObstacle() is null).OrderBy(a => a.Identity)
        .Select(a => new LookupItem(a.Id, $"{a.Identity} · {a.Kind.Text()} · {OwnerOf(a)} · {a.ReproductiveStatus.Text()}")).ToList());

    public IReadOnlyList<TimelineRow> Timeline(Guid animalId) => Read(uow =>
    {
        if (uow.Find<RegisteredAnimal>(animalId) is not Animal animal) return [];
        var records = Details(uow).Where(r => r.AnimalId == animalId).ToList();
        var outcomes = InseminationRules.Outcomes(records);
        var rows = records.Select(r => new TimelineRow(r.Date, r.Event.Text(), string.Join(" · ", new[]
            { Describe(r), outcomes.TryGetValue(r.Id, out var outcome) ? outcome.Text() : r.Result?.Text() }.Where(t => !string.IsNullOrEmpty(t))), false)).ToList();

        var parameter = uow.ParametersOf(animal.Kind);
        if (animal.ReproductiveStatus == ReproductiveStatus.Inseminated && LastInsemination(records) is { } last && parameter is not null)
        {
            rows.Add(new TimelineRow(last.Date.AddDays(uow.InseminationSettings().EstrusRecheckDay), "Kızgınlığa dönüş kontrolü", "", true));
            rows.Add(new TimelineRow(last.Date.AddDays(parameter.CheckMinDays), "Gebelik muayenesi", $"en geç {last.Date.AddDays(parameter.CheckMaxDays).ToText()}", true));
            rows.Add(new TimelineRow(last.Date.AddDays(parameter.GestationDays), "Beklenen doğum", "gebe kaldıysa", true));
        }

        if (animal is { IsPregnant: true, ExpectedBirthDate: { } birth })
        {
            rows.Add(new TimelineRow(birth, "Beklenen doğum", "", true));
            if (animal is Cattle cow && cow.DryOffObstacle(Today) is null && parameter is not null) rows.Add(new TimelineRow(birth.AddDays(-parameter.DryOffDays), "Kuruya ayırma", "", true));
        }

        rows.AddRange(uow.Query<SyncProtocolTask>().AsNoTracking().Include(t => t.Run).Where(t => t.Run.AnimalId == animalId).ToList()
            .Select(t => new TimelineRow(t.CompletedOn ?? t.Date, t.Run.ProtocolName, t.Description, !t.IsCompleted)));
        return rows.OrderByDescending(r => r.Date).ToList();
    });

    public InseminationStatistics Statistics(DateOnly from, DateOnly to, Guid? farmId) => Read(uow => Calculate(uow, from, to, farmId));

    /// <summary>Tohumlama başına sayılır; sonucu belli olmayan tohumlama orana girmez.</summary>
    private static InseminationStatistics Calculate(IUnitOfWork uow, DateOnly from, DateOnly to, Guid? farmId)
    {
        var byAnimal = Details(uow).Where(r => farmId == null || r.Animal.FarmId == farmId).ToList().GroupBy(r => r.AnimalId).ToList();
        var items = new List<(ReproductionRecord Record, InseminationOutcome Outcome, int Order)>();
        var intervals = new List<int>();
        foreach (var records in byAnimal)
        {
            var outcomes = InseminationRules.Outcomes(records);
            items.AddRange(records.Where(r => r.Event == ReproductionEventType.Insemination && r.Date >= from && r.Date <= to)
                .Select(r => (r, outcomes[r.Id], r.InseminationOrder ?? InseminationRules.OrderOn(records.Where(x => x.Id != r.Id), r.Date))));
            var births = records.Where(r => r.Event == ReproductionEventType.Birth).Select(r => r.Date).Order().ToList();
            intervals.AddRange(births.Zip(births.Skip(1)).Where(p => p.Second >= from && p.Second <= to).Select(p => p.Second.DayNumber - p.First.DayNumber));
        }

        InseminationRate Rate(string group, string name, IEnumerable<InseminationOutcome> outcomes)
        {
            var list = outcomes.ToList();
            return new InseminationRate(group, name, list.Count, list.Count(o => o != InseminationOutcome.Unknown), list.Count(o => o == InseminationOutcome.Pregnant));
        }

        IEnumerable<InseminationRate> By(string group, Func<(ReproductionRecord Record, InseminationOutcome Outcome, int Order), string> name) =>
            items.GroupBy(name).Select(g => Rate(group, g.Key, g.Select(i => i.Outcome))).OrderByDescending(r => r.Total).ThenBy(r => r.Name);

        return new InseminationStatistics(Rate("", "Tümü", items.Select(i => i.Outcome)), Rate("", "İlk tohumlama", items.Where(i => i.Order == 1).Select(i => i.Outcome)),
            intervals.Count == 0 ? null : (int)Math.Round(intervals.Average()),
            [
                .. By("Boğa", i => i.Record.Bull?.Name ?? "Doğal aşım / boğa yok"),
                .. By("Tohumlayan", i => i.Record.Inseminator?.FullName ?? "Dr. " + i.Record.Veterinarian.FullName),
                .. By("Tohumlama sırası", i => i.Order >= 3 ? "3. ve sonrası" : $"{i.Order}. tohumlama").OrderBy(r => r.Name)
            ]);
    }

    public Result<Guid> Save(ReproductionEventForm form) => Write(Permission.EditRecords, uow =>
    {
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId) as Animal;
        var records = animal is null ? [] : uow.RecordsOf(animal.Id);
        var insemination = InseminationRules.Current(records);
        var isCheck = form.Event == ReproductionEventType.PregnancyCheck;
        var isBirth = form.Event == ReproductionEventType.Birth;
        var gestation = animal is null ? null : uow.ParametersOf(animal.Kind)?.GestationDays;
        var isPositive = isCheck && form.Result == PregnancyResult.Pregnant;
        var expected = insemination is not null && gestation is { } days ? insemination.Date.AddDays(days) : form.ExpectedBirthDate;
        var validator = Common(uow, animal, form.VeterinarianId, form.Date, records)
            .Check(form.Event is ReproductionEventType.Estrus or ReproductionEventType.PregnancyCheck or ReproductionEventType.Abortion or ReproductionEventType.Birth,
                nameof(form.Event), "Tohumlama ve kuruya ayırma kendi penceresinden kaydedilir.")
            .Check(!isCheck || form.Result is not null, nameof(form.Result), "Muayene sonucu seçilmelidir.")
            .Check(!isCheck || animal?.ReproductiveStatus != ReproductiveStatus.Dry, nameof(form.Event), "Hayvan kuruda; doğum ya da düşük kaydedin.")
            .Check(!isPositive || expected is not null, nameof(form.ExpectedBirthDate), "Tohumlama kaydı yok; beklenen doğum tarihini yazın.")
            .Check(!isPositive || expected is null || expected >= form.Date, nameof(form.ExpectedBirthDate), "Beklenen doğum muayeneden önce olamaz.")
            .Check(form.Event is not (ReproductionEventType.Birth or ReproductionEventType.Abortion) || animal is null or { HasActiveCycle: true }, nameof(form.Event),
                "Hayvan gebe ya da tohumlanmış görünmüyor; önce gebelik muayenesini kaydedin.")
            .Check(form.Event != ReproductionEventType.Estrus || animal is null or { IsPregnant: false }, nameof(form.Event), "Gebe hayvana kızgınlık kaydedilemez.")
            .Check(!isBirth || form.OffspringCount is >= 1 and <= 20, nameof(form.OffspringCount), "Yavru sayısı 1 ile 20 arasında olmalıdır.")
            .Check(!isBirth || form.BirthEase is not null, nameof(form.BirthEase), "Doğum kolaylığı seçilmelidir.")
            .MaxLength(form.Note, nameof(form.Note), "Not", 500);
        if (!validator.IsValid) return validator.Fail<Guid>();

        var record = new ReproductionRecord
        {
            AnimalId = animal!.Id, VeterinarianId = form.VeterinarianId!.Value, Event = form.Event, Date = form.Date, Result = isCheck ? form.Result : null,
            RelatedInseminationId = form.Event == ReproductionEventType.Estrus ? null : insemination?.Id, OffspringCount = isBirth ? form.OffspringCount : null,
            BirthEase = isBirth ? form.BirthEase : null, Note = Clean(form.Note)
        };
        uow.Add(record);
        if (isBirth && animal is Cattle cow) cow.LactationNo++;
        SetStatus(animal, form.Event, form.Result, expected);
        return Result<Guid>.Ok(record.Id, $"{animal.Identity}: {form.Event.Text().ToLower(Formatting.Turkish)} kaydedildi."
            + (isPositive ? $" Beklenen doğum {expected!.Value.ToText()}." : ""));
    });

    private Validator Common(IUnitOfWork uow, Animal? animal, Guid? veterinarianId, DateOnly date, List<ReproductionRecord> records) => new Validator()
        .Check(animal.BreedingObstacle() is null, "AnimalId", animal.BreedingObstacle() ?? "")
        .Check(uow.Find<Veterinarian>(veterinarianId) is { IsDeleted: false }, "VeterinarianId", "Veteriner seçilmelidir.")
        .Check(date <= Today, "Date", "Tarih ileri bir gün olamaz.")
        .Check(animal is null || date > animal.BirthDate, "Date", "Tarih hayvanın doğumundan önce olamaz.")
        .Check(records.Count == 0 || date >= records.Max(r => r.Date), "Date", records.Count == 0 ? "" : $"Hayvanın son üreme kaydı {records.Max(r => r.Date).ToText()} tarihli; daha eski olay eklenemez.");

    private static void SetStatus(Animal animal, ReproductionEventType type, PregnancyResult? result, DateOnly? expectedBirth)
    {
        var status = (type, result) switch
        {
            (ReproductionEventType.Insemination, _) => ReproductiveStatus.Inseminated,
            (ReproductionEventType.PregnancyCheck, PregnancyResult.Pregnant) => ReproductiveStatus.Pregnant,
            (ReproductionEventType.PregnancyCheck, PregnancyResult.Open) or (ReproductionEventType.Abortion, _) => ReproductiveStatus.Open,
            (ReproductionEventType.DryOff, _) => ReproductiveStatus.Dry,
            (ReproductionEventType.Birth, _) => ReproductiveStatus.Postpartum,
            _ => animal.ReproductiveStatus
        };
        animal.ReproductiveStatus = status;
        if (!animal.IsPregnant) animal.ExpectedBirthDate = null;
        else if (type == ReproductionEventType.PregnancyCheck && expectedBirth is not null) animal.ExpectedBirthDate = expectedBirth;
    }

    public IReadOnlyList<LookupItem> DryOffCandidates() => Read(uow => PreventiveCalendar.Animals(uow).OfType<Cattle>().ToList().Where(c => c.DryOffObstacle(Today) is null)
        .OrderBy(c => c.ExpectedBirthDate).Select(c => new LookupItem(c.Id, $"{c.Identity} · {OwnerOf(c)} · beklenen doğum {c.ExpectedBirthDate?.ToText() ?? "yok"}")).ToList());

    public IReadOnlyList<MedicineOption> DryOffMedicines() => Read(uow =>
    {
        var ledger = new StockLedger(uow, Now, CurrentUserId);
        return uow.Query<StockItem>().AsNoTracking().Where(i => i.Type == StockType.Medicine).ToList().Where(i => i.SuitsKind(AnimalKind.Cattle))
            .Select(i => new MedicineOption(i.Id, i.Name, i.Unit, ledger.Available(i), i.ForbiddenInLactation)).Where(i => i.Available > 0)
            .OrderByDescending(i => i.Name.Matches("kuru dönem")).ThenBy(i => i.Name).ToList();
    });

    public Result<Guid> DryOff(DryOffForm form) => Write(Permission.EditRecords, uow =>
    {
        var cow = uow.Find<RegisteredAnimal>(form.AnimalId) as Cattle;
        var obstacle = cow is null ? "İnek seçilmelidir." : cow.DryOffObstacle(form.Date);
        var validator = Common(uow, cow, form.VeterinarianId, form.Date, cow is null ? [] : uow.RecordsOf(cow.Id))
            .Check(obstacle is null, nameof(form.AnimalId), obstacle ?? "")
            .Range(form.Quarters, 1, 4, nameof(form.Quarters), "Meme lobu sayısı");
        if (!validator.IsValid) return validator.Fail<Guid>();

        var record = new ReproductionRecord { AnimalId = cow!.Id, VeterinarianId = form.VeterinarianId!.Value, Event = ReproductionEventType.DryOff, Date = form.Date };
        var message = "";
        if (form.StockItemId is { } medicine)
        {
            // "Süt veren hayvanda kullanılmaz" kuralı, kuruya ayrılmış hâline göre denetlenir.
            var treatment = new TreatmentWriter(uow, Now, CurrentUserId).Add(new TreatmentForm
            {
                AnimalId = cow.Id, Diagnosis = DryOffDiagnosis, StockItemId = medicine, Dose = form.Dose, Route = AdministrationRoute.Intramammary, TimesPerDay = form.Quarters,
                VeterinarianId = form.VeterinarianId, StartsOn = form.Date
            }, isDriedOff: true);
            if (!treatment.IsSuccess) return treatment.FieldErrors.Count > 0 ? Result<Guid>.Invalid(treatment.FieldErrors) : Result<Guid>.Fail(treatment.Message);
            record.TreatmentId = treatment.Value.Id;
            message = " Kuru dönem tedavisi yazıldı.";
        }

        uow.Add(record);
        SetStatus(cow, ReproductionEventType.DryOff, null, null);
        return Result<Guid>.Ok(record.Id, $"{cow.Identity} kuruya ayrıldı.{message}");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<ReproductionRecord>(id) is not { } record) return Result.Fail(NotFound);
        if (uow.Find<RegisteredAnimal>(record.AnimalId) is not Animal { IsDeleted: false } animal) return Result.Fail("Kayıttan çıkmış hayvanın üreme kaydı silinemez.");
        var ordered = InseminationRules.Ordered(uow.RecordsOf(animal.Id));
        if (ordered[^1].Id != id) return Result.Fail("Yalnız hayvanın en son üreme kaydı silinebilir.");
        if (record.TreatmentId is not null) return Result.Fail("Kuru dönem ilacı verilmiş; kayıt silinemez.");

        if (record.Event == ReproductionEventType.Insemination)
        {
            new StockLedger(uow, Now, CurrentUserId).Return(SourceTypes.Insemination, id, "Tohumlama kaydı silindi");
            var billing = new ServiceBilling(uow, Now);
            billing.Cancel(SourceTypes.InseminationService, id, "tohumlama kaydı silindi");
            billing.Cancel(SourceTypes.InseminationSemen, id, "tohumlama kaydı silindi");
            foreach (var step in uow.Query<SyncProtocolTask>().Where(t => t.ReproductionRecordId == id).ToList())
                (step.IsCompleted, step.CompletedOn, step.ReproductionRecordId) = (false, null, null);
        }

        if (record.Event == ReproductionEventType.Birth && animal is Cattle { LactationNo: > 0 } cow) cow.LactationNo--;
        uow.Remove(record);

        // Durum, kalan kayıtlar baştan yürütülerek bulunur.
        var gestation = uow.ParametersOf(animal.Kind)?.GestationDays;
        var enteredBirthDate = animal.ExpectedBirthDate;
        animal.ReproductiveStatus = ReproductiveStatus.Open;
        animal.ExpectedBirthDate = null;
        foreach (var earlier in ordered.SkipLast(1))
        {
            var insemination = ordered.Find(r => r.Id == earlier.RelatedInseminationId);
            SetStatus(animal, earlier.Event, earlier.Result, insemination is not null && gestation is { } days ? insemination.Date.AddDays(days) : enteredBirthDate);
        }

        return Result.Ok($"Kayıt silindi; {animal.Identity} şimdi \"{animal.ReproductiveStatus.Text()}\".");
    });
}
