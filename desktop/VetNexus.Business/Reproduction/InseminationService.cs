using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;
using VetNexus.Business.Stock;

namespace VetNexus.Business.Reproduction;

public sealed record InseminationForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public InseminationMethod Method { get; init; }
    public Guid? BullId { get; init; }

    /// <summary>Boşsa son kullanma tarihi en yakın payet kullanılır.</summary>
    public Guid? StockBatchId { get; init; }

    /// <summary>Boşsa tohumlamayı veteriner yapmıştır.</summary>
    public Guid? InseminatorId { get; init; }
    public DateTime InseminatedAt { get; init; }
    public DateTime? EstrusAt { get; init; }
    public EstrusDetectionMethod? EstrusDetection { get; init; }
    public string? Note { get; init; }
}

/// <summary>Kaydetmeden önce gösterilen hesap.</summary>
public sealed record InseminationPreview(
    int Order, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, DateOnly EstrusRecheck, DateOnly? CheckFrom, DateOnly? CheckTo, DateOnly? ExpectedBirth,
    decimal ServicePrice, decimal SemenPrice, string? LotNo);

/// <summary>Suni tohumlama ve doğal aşım kaydı.</summary>
public interface IInseminationService
{
    /// <summary>Tohumlanabilecek dişiler: gebe olmayan sığır, koyun, keçi ve at.</summary>
    IReadOnlyList<(Guid Id, string Text, AnimalKind Kind)> Candidates();

    /// <summary>Türün boğa/koç/teke listesi; kullanılabilir payet sayısıyla.</summary>
    IReadOnlyList<LookupItem> Bulls(AnimalKind kind);
    IReadOnlyList<LookupItem> Straws(Guid bullId);
    IReadOnlyList<LookupItem> Inseminators();
    Result<InseminationPreview> Preview(InseminationForm form);

    /// <summary>Kaydı, payet düşümünü, hizmet ve sperma borcunu birlikte yazar; varsa protokolün tohumlama adımını tamamlar.</summary>
    Result<Guid> Save(InseminationForm form);
}

internal sealed class InseminationService(ServiceContext context) : ServiceBase(context), IInseminationService
{
    private sealed record Prepared(InseminationPreview Preview, Validator Blocks, Animal Animal, Bull? Bull, StockItem? Semen, StockBatch? Straw, ServiceCharge? Service, ServiceCharge? SemenCharge);

    public IReadOnlyList<(Guid Id, string Text, AnimalKind Kind)> Candidates() => Read(uow => PreventiveCalendar.Animals(uow).OfType<Animal>()
        .Where(a => a.Sex == Sex.Female && ReproductionData.InseminableKinds.Contains(a.Kind)).ToList().Where(a => !a.IsPregnant).OrderBy(a => a.Identity)
        .Select(a => (a.Id, $"{a.Identity} · {a.Kind.Text()} · {a.Farm?.Name ?? a.OwnerCustomer?.DisplayName} · {a.ReproductiveStatus.Text()}", a.Kind)).ToList());

    public IReadOnlyList<LookupItem> Bulls(AnimalKind kind) => Read(uow =>
    {
        var ledger = new StockLedger(uow, Now, CurrentUserId);
        var items = uow.Query<StockItem>().Where(i => i.BullId != null).ToList().ToLookup(i => i.BullId!.Value);
        return uow.Query<Bull>().Where(b => b.Kind == kind).OrderBy(b => b.Name).ToList()
            .Select(b => new LookupItem(b.Id, $"{b.Name} ({b.RegistryNo}) · {items[b.Id].Sum(ledger.Available):0} payet")).ToList();
    });

    public IReadOnlyList<LookupItem> Straws(Guid bullId) => Read(uow => uow.Query<StockBatch>().Include(b => b.NitrogenTank)
        .Where(b => b.StockItem.BullId == bullId && !b.StockItem.IsDeleted && b.Amount > 0 && b.ExpiresOn >= Today).OrderBy(b => b.ExpiresOn).ToList()
        .Select(b => new LookupItem(b.Id, $"{b.LotNo} · {b.Amount:0} payet · {b.NitrogenTank?.Name}{(b.Canister is { } c ? $" / kanister {c}" : "")}")).ToList());

    public IReadOnlyList<LookupItem> Inseminators() => Read(uow =>
        uow.Query<Inseminator>().OrderBy(i => i.FullName).Select(i => new LookupItem(i.Id, i.FullName)).ToList());

    public Result<InseminationPreview> Preview(InseminationForm form) => Read(uow =>
    {
        var prepared = Prepare(uow, form);
        return prepared.IsSuccess ? prepared.Value.Preview : Result<InseminationPreview>.Invalid(prepared.FieldErrors);
    });

    private Result<Prepared> Prepare(IUnitOfWork uow, InseminationForm form)
    {
        var animal = PreventiveCalendar.Animals(uow).FirstOrDefault(a => a.Id == form.AnimalId) as Animal;
        var isArtificial = form.Method == InseminationMethod.Artificial;
        var bull = uow.Find<Bull>(form.BullId);
        var validator = new Validator()
            .Check(animal is not null, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(!isArtificial || bull is not null, nameof(form.BullId), "Suni tohumlamada boğa seçilmelidir.")
            .MaxLength(form.Note, nameof(form.Note), "Not", 500);
        if (!validator.IsValid) return validator.Fail<Prepared>();

        var errors = new List<string>();
        void Block(bool isBlocked, string field, string message)
        {
            if (!isBlocked) return;
            errors.Add(message);
            validator.Check(false, field, message);
        }

        var date = DateOnly.FromDateTime(form.InseminatedAt);
        var records = uow.RecordsOf(animal!.Id);
        Block(!ReproductionData.InseminableKinds.Contains(animal.Kind), nameof(form.AnimalId), "Tohumlama yalnız sığır, koyun, keçi ve atta kaydedilir.");
        Block(animal.BreedingObstacle() is not null, nameof(form.AnimalId), animal.BreedingObstacle() ?? "");
        Block(animal.IsPregnant, nameof(form.AnimalId), "Hayvan gebe görünüyor; önce gebelik muayenesini kaydedin.");
        Block(form.InseminatedAt > Now, nameof(form.InseminatedAt), "Tohumlama zamanı ileri bir zaman olamaz.");
        Block(date <= animal.BirthDate, nameof(form.InseminatedAt), "Tohumlama hayvanın doğumundan önce olamaz.");
        Block(records.Count > 0 && date < records.Max(r => r.Date), nameof(form.InseminatedAt), "Hayvanın daha yeni bir üreme kaydı var; daha eski tohumlama eklenemez.");
        Block(form.EstrusAt > form.InseminatedAt, nameof(form.EstrusAt), "Kızgınlık tespiti tohumlamadan sonra olamaz.");
        Block(bull is not null && bull.Kind != animal.Kind, nameof(form.BullId), $"{bull?.Name} bu türe ait değil.");

        StockItem? semen = null;
        StockBatch? straw = null;
        if (isArtificial && errors.Count == 0)
        {
            semen = uow.Query<StockItem>().FirstOrDefault(i => i.BullId == bull!.Id);
            var chosen = uow.Find<StockBatch>(form.StockBatchId);
            Block(semen is null, nameof(form.BullId), $"{bull!.Name} için depoda sperma kalemi yok.");
            Block(chosen is not null && (chosen.StockItemId != semen?.Id || !StockLedger.IsUsable(chosen, Today)), nameof(form.StockBatchId), "Seçilen payet kullanılamaz; başka lot seçin.");
            if (errors.Count == 0)
            {
                var plan = new StockLedger(uow, Now, CurrentUserId).Plan(semen!, 1, chosen?.Id);
                Block(!plan.IsSuccess, nameof(form.BullId), plan.Message);
                straw = plan.IsSuccess ? plan.Value[0].Batch : null;
            }
        }

        var settings = uow.InseminationSettings();
        var parameter = uow.ParametersOf(animal.Kind);
        var maternalGrandsire = animal.MotherId is { } motherId ? uow.QueryAll<RegisteredAnimal>().OfType<Animal>().Where(a => a.Id == motherId).Select(a => a.SireBullId).FirstOrDefault() : null;
        var warnings = new[]
        {
            InseminationRules.TimingWarning(form.EstrusAt, form.InseminatedAt, settings), InseminationRules.KinshipWarning(bull, animal.SireBullId, maternalGrandsire),
            InseminationRules.ConsecutiveFailures(records) is >= InseminationRules.RepeatBreederThreshold and var failures
                ? $"Tekrarlayan hayvan: art arda {failures} tohumlama tutmadı. Muayene önerilir." : null,
            animal.ReproductiveStatus == ReproductiveStatus.Inseminated ? "Önceki tohumlamanın sonucu girilmemiş; bu kayıtla \"tutmadı\" sayılır." : null,
            records.LastOrDefault(r => r.Event == ReproductionEventType.Birth) is { } birth && parameter is not null && date < birth.Date.AddDays(parameter.PostpartumWaitDays)
                ? $"Doğumdan sonra beklenmesi önerilen {parameter.PostpartumWaitDays} gün dolmadı." : null
        }.OfType<string>().ToList();

        var billing = new ServiceBilling(uow, Now);
        var service = isArtificial ? billing.Quote(animal, ServiceType.Insemination) : null;
        var semenCharge = isArtificial && semen is not null ? billing.ChargeFor(animal, semen.SalePrice) : null;
        var preview = new InseminationPreview(InseminationRules.OrderOn(records, date), errors, warnings, date.AddDays(settings.EstrusRecheckDay),
            parameter is null ? null : date.AddDays(parameter.CheckMinDays), parameter is null ? null : date.AddDays(parameter.CheckMaxDays),
            parameter is null ? null : date.AddDays(parameter.GestationDays), service?.Amount ?? 0, semenCharge?.Amount ?? 0, straw?.LotNo);
        return new Prepared(preview, validator, animal, bull, semen, straw, service, semenCharge);
    }

    public Result<Guid> Save(InseminationForm form) => Write(Permission.EditRecords, uow =>
    {
        var result = Prepare(uow, form);
        if (!result.IsSuccess) return Result<Guid>.Invalid(result.FieldErrors);
        var (preview, blocks, prepared, bull, semen, straw, service, semenCharge) = result.Value;
        if (!blocks.IsValid) return blocks.Fail<Guid>();

        var animal = (Animal)uow.Find<RegisteredAnimal>(prepared.Id)!;
        var record = new ReproductionRecord
        {
            AnimalId = animal.Id, VeterinarianId = form.VeterinarianId!.Value, Event = ReproductionEventType.Insemination, Date = DateOnly.FromDateTime(form.InseminatedAt),
            Method = form.Method, BullId = bull?.Id, SemenInfo = bull?.Name, StockBatchId = straw?.Id, InseminatorId = uow.Find<Inseminator>(form.InseminatorId)?.Id,
            EstrusAt = form.EstrusAt, EstrusDetection = form.EstrusAt is null ? null : form.EstrusDetection, InseminatedAt = form.InseminatedAt, InseminationOrder = preview.Order,
            Note = Clean(form.Note)
        };
        if (semen is not null)
        {
            var deducted = new StockLedger(uow, Now, CurrentUserId)
                .Deduct(semen, 1, StockMovementType.Application, SourceTypes.Insemination, record.Id, $"Tohumlama — {animal.Identity}", straw!.Id);
            if (!deducted.IsSuccess) return Result<Guid>.Fail(deducted.Message);
        }

        // Sabit zamanlı tohumlama bekleyen protokol varsa adımı bu kayıt tamamlar.
        if (uow.Query<SyncProtocolTask>().Where(t => t.Run.AnimalId == animal.Id && t.IsInsemination && !t.IsCompleted).OrderByDescending(t => t.Run.StartsOn).FirstOrDefault() is { } step)
        {
            (step.IsCompleted, step.CompletedOn, step.ReproductionRecordId) = (true, record.Date, record.Id);
            record.ProtocolRunId = step.RunId;
        }

        uow.Add(record);
        (animal.ReproductiveStatus, animal.ExpectedBirthDate) = (ReproductiveStatus.Inseminated, null);
        var billing = new ServiceBilling(uow, Now);
        if (service is not null) billing.Bill(service, $"Tohumlama hizmeti — {animal.Identity}", SourceTypes.InseminationService, record.Id, record.VeterinarianId);
        if (semenCharge is not null) billing.Bill(semenCharge, $"Sperma – {bull!.Name} (1 payet) — {animal.Identity}", SourceTypes.InseminationSemen, record.Id, record.VeterinarianId);
        var total = preview.ServicePrice + preview.SemenPrice;
        return Result<Guid>.Ok(record.Id, $"{animal.Identity}: {preview.Order}. tohumlama kaydedildi{(total > 0 ? $", {total.ToMoney()} borç yazıldı" : "")}.");
    });
}
