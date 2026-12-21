using VetNexus.Business.Clinic;

namespace VetNexus.Business.Reproduction;

public sealed record ProtocolStepForm
{
    public int Day { get; init; }
    public string? Description { get; init; }
    public Guid? StockItemId { get; init; }
    public decimal Dose { get; init; }
    public AdministrationRoute Route { get; init; } = AdministrationRoute.IM;
    public bool IsInsemination { get; init; }
}

public sealed record ProtocolForm
{
    public Guid? Id { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<ProtocolStepForm> Steps { get; init; } = [];
}

public sealed record ProtocolRow(Guid Id, string Name, string? Description, string Steps, ProtocolForm Form);

public sealed record ProtocolRunRow(Guid Id, string Protocol, string Animal, DateOnly StartsOn, int Completed, int Total, DateOnly? NextDate, string Veterinarian)
{
    public string Progress => $"{Completed} / {Total}";
    public string Status => Completed == Total ? "Tamamlandı" : "Sürüyor";
}

/// <summary>Kızgınlık senkronizasyonu: şablonlar ve hayvanlarda başlatılan protokoller.</summary>
public interface ISyncProtocolService
{
    IReadOnlyList<ProtocolRow> Templates();
    IReadOnlyList<ProtocolRunRow> Runs();
    IReadOnlyList<LookupItem> Medicines();
    Result<Guid> SaveTemplate(ProtocolForm form);
    Result DeleteTemplate(Guid id);
    Result<Guid> Start(Guid? protocolId, Guid? animalId, Guid? veterinarianId, DateOnly startsOn);

    /// <summary>İlaç adımını tedavi kaydıyla uygular (stok, arınma, borç). Tohumlama adımını tohumlama kaydı tamamlar.</summary>
    Result CompleteStep(Guid taskId, Guid? veterinarianId, DateOnly date);

    /// <summary>Yapılmamış adımları kaldırır; yapılanlar kayıtta kalır.</summary>
    Result Stop(Guid runId);
}

internal sealed class SyncProtocolService(ServiceContext context) : ServiceBase(context), ISyncProtocolService
{
    private const int MaxDays = 60, OldestStartDays = 30;

    public IReadOnlyList<ProtocolRow> Templates() => Read(uow => uow.Query<SyncProtocol>().AsNoTracking().Include(p => p.Steps).ThenInclude(s => s.StockItem).OrderBy(p => p.Name).ToList()
        .Select(p => new ProtocolRow(p.Id, p.Name, p.Description,
            string.Join("  →  ", p.Steps.OrderBy(s => s.Order).Select(s => $"{s.Day}. gün {(s.StockItem is { } m ? $"{m.Name} {s.Dose.ToAmount(m.Unit)}" : s.Description)}")),
            new ProtocolForm
            {
                Id = p.Id, Name = p.Name, Description = p.Description,
                Steps = p.Steps.OrderBy(s => s.Order).Select(s => new ProtocolStepForm
                {
                    Day = s.Day, Description = s.Description, StockItemId = s.StockItemId, Dose = s.Dose, Route = s.Route, IsInsemination = s.IsInsemination
                }).ToList()
            })).ToList());

    public IReadOnlyList<ProtocolRunRow> Runs() => Read(uow => uow.Query<SyncProtocolRun>().AsNoTracking().Include(r => r.Tasks).Include(r => r.Animal).Include(r => r.Veterinarian)
        .OrderByDescending(r => r.StartsOn).ToList().Select(r => new ProtocolRunRow(r.Id, r.ProtocolName, r.Animal.Identity, r.StartsOn, r.Tasks.Count(t => t.IsCompleted),
            r.Tasks.Count, r.Tasks.Where(t => !t.IsCompleted).Select(t => (DateOnly?)t.Date).Min(), r.Veterinarian.FullName)).ToList());

    public IReadOnlyList<LookupItem> Medicines() => Read(uow =>
        uow.Query<StockItem>().Where(i => i.Type == StockType.Medicine).OrderBy(i => i.Name).Select(i => new LookupItem(i.Id, i.Name)).ToList());

    public Result<Guid> SaveTemplate(ProtocolForm form) => Write(Permission.ManageSettings, uow =>
    {
        var medicines = uow.Query<StockItem>().Where(i => i.Type == StockType.Medicine).Select(i => i.Id).ToHashSet();
        var validator = new Validator().Required(form.Name, nameof(form.Name), "Protokol adı", 100).MaxLength(form.Description, nameof(form.Description), "Açıklama", 500)
            .Check(form.Steps.Count > 0, nameof(form.Steps), "En az bir adım ekleyin.")
            .Check(form.Steps.All(s => s.Day is >= 0 and <= MaxDays), nameof(form.Steps), $"Adım günü 0 ile {MaxDays} arasında olmalıdır.")
            .Check(form.Steps.Count(s => s.IsInsemination) <= 1, nameof(form.Steps), "Protokolde en çok bir tohumlama adımı olabilir.")
            .Check(form.Steps.All(s => s.IsInsemination || s.StockItemId is { } id && medicines.Contains(id) && s.Dose > 0), nameof(form.Steps), "Her ilaç adımında ilaç ve doz seçilmelidir.")
            .Check(form.Steps.All(s => (s.Description?.Length ?? 0) <= 150), nameof(form.Steps), "Adım açıklaması en çok 150 karakter olabilir.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var protocol = form.Id is null ? new SyncProtocol() : uow.Query<SyncProtocol>().Include(p => p.Steps).FirstOrDefault(p => p.Id == form.Id);
        if (protocol is null) return Result<Guid>.Fail(NotFound);
        if (form.Id is null) uow.Add(protocol);
        (protocol.Name, protocol.Description) = (form.Name!.Trim(), Clean(form.Description));
        uow.Repository<SyncProtocolStep>().RemoveRange(protocol.Steps.ToList());
        var order = 0;
        foreach (var step in form.Steps.OrderBy(s => s.Day))
            uow.Add(new SyncProtocolStep
            {
                ProtocolId = protocol.Id, Order = ++order, Day = step.Day, Description = Clean(step.Description) ?? (step.IsInsemination ? "Sabit zamanlı tohumlama" : "İlaç uygulaması"),
                StockItemId = step.IsInsemination ? null : step.StockItemId, Dose = step.IsInsemination ? 0 : step.Dose, Route = step.Route, IsInsemination = step.IsInsemination
            });
        return Result<Guid>.Ok(protocol.Id, $"{protocol.Name} kaydedildi. Süren protokoller eski adımlarıyla devam eder.");
    });

    public Result DeleteTemplate(Guid id) => Write(Permission.ManageSettings, uow =>
    {
        if (uow.Find<SyncProtocol>(id) is not { } protocol) return Result.Fail(NotFound);
        if (uow.Query<SyncProtocolRun>().Any(r => r.ProtocolId == id)) return Result.Fail("Protokol hayvanlarda kullanılmış; silinemez.");
        uow.Remove(protocol);
        return Result.Ok($"{protocol.Name} silindi.");
    });

    public Result<Guid> Start(Guid? protocolId, Guid? animalId, Guid? veterinarianId, DateOnly startsOn) => Write(Permission.EditRecords, uow =>
    {
        var protocol = uow.Query<SyncProtocol>().Include(p => p.Steps).FirstOrDefault(p => p.Id == protocolId);
        var animal = uow.Find<RegisteredAnimal>(animalId);
        var validator = new Validator().Check(protocol is not null, "ProtocolId", "Protokol seçilmelidir.")
            .Check(animal.BreedingObstacle() is null, "AnimalId", animal.BreedingObstacle() ?? "")
            .Check(animal is null || ReproductionData.InseminableKinds.Contains(animal.Kind), "AnimalId", "Protokol yalnız sığır, koyun, keçi ve ata başlatılır.")
            .Check(animal is not Animal { IsPregnant: true }, "AnimalId", "Gebe hayvana senkronizasyon protokolü başlatılmaz.")
            .Check(animal is null || !uow.Query<SyncProtocolTask>().Any(t => t.Run.AnimalId == animal.Id && !t.IsCompleted), "AnimalId", "Bu hayvanda süren bir protokol var.")
            .Check(uow.Find<Veterinarian>(veterinarianId) is { IsDeleted: false }, "VeterinarianId", "Veteriner seçilmelidir.")
            .Check(startsOn >= Today.AddDays(-OldestStartDays), "StartsOn", $"Başlangıç {OldestStartDays} günden eski olamaz.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var run = new SyncProtocolRun
        {
            ProtocolId = protocol!.Id, ProtocolName = protocol.Name, AnimalId = animal!.Id, VeterinarianId = veterinarianId!.Value, StartsOn = startsOn,
            Tasks = protocol.Steps.OrderBy(s => s.Order).Select(s => new SyncProtocolTask
            {
                Order = s.Order, Day = s.Day, Date = startsOn.AddDays(s.Day), Description = s.Description, StockItemId = s.StockItemId, Dose = s.Dose, Route = s.Route,
                IsInsemination = s.IsInsemination
            }).ToList()
        };
        uow.Add(run);
        return Result<Guid>.Ok(run.Id, $"{animal.Identity}: {protocol.Name} başlatıldı.");
    });

    public Result CompleteStep(Guid taskId, Guid? veterinarianId, DateOnly date) => Write(Permission.EditRecords, uow =>
    {
        var step = uow.Query<SyncProtocolTask>().Include(t => t.Run).FirstOrDefault(t => t.Id == taskId);
        if (step is null) return Result.Fail(NotFound);
        if (step.IsInsemination) return Result.Fail("Bu adım tohumlama kaydıyla tamamlanır.");
        if (step.IsCompleted) return Result.Fail("Bu adım zaten uygulandı.");
        var validator = new Validator().Check(date <= Today, "Date", "Uygulama ileri bir tarih olamaz.").Check(date >= step.Run.StartsOn, "Date", "Uygulama protokolün başlangıcından önce olamaz.");
        if (!validator.IsValid) return validator.Fail();
        var treatment = new TreatmentWriter(uow, Now, CurrentUserId).Add(new TreatmentForm
        {
            AnimalId = step.Run.AnimalId, Diagnosis = $"Senkronizasyon: {step.Run.ProtocolName} – {step.Description}", StockItemId = step.StockItemId, Dose = step.Dose, Route = step.Route,
            VeterinarianId = veterinarianId, StartsOn = date
        });
        if (!treatment.IsSuccess) return treatment.FieldErrors.Count > 0 ? Result.Invalid(treatment.FieldErrors) : Result.Fail(treatment.Message);
        (step.IsCompleted, step.CompletedOn, step.TreatmentId) = (true, date, treatment.Value.Id);
        return Result.Ok($"Adım uygulandı. {treatment.Message}");
    });

    public Result Stop(Guid runId) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Query<SyncProtocolRun>().Include(r => r.Tasks).FirstOrDefault(r => r.Id == runId) is not { } run) return Result.Fail(NotFound);
        var open = run.Tasks.Where(t => !t.IsCompleted).ToList();
        if (open.Count == 0) return Result.Fail("Protokol zaten tamamlanmış.");
        if (open.Count == run.Tasks.Count) uow.Remove(run);
        else uow.Repository<SyncProtocolTask>().RemoveRange(open);
        return Result.Ok("Protokol durduruldu.");
    });
}
