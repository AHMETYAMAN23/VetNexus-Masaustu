using VetNexus.Business.Ai;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Clinic;

public sealed record DischargeInstructionView(
    Guid Id, Guid HospitalizationId, string Animal, string Customer, string Text, DateOnly? CheckupDate, DischargeInstructionStatus Status, string? ApprovedBy, DateTime? ApprovedAt,
    byte[] RowVersion)
{
    public bool IsApproved => Status == DischargeInstructionStatus.Approved;
}

/// <summary>Sahibe verilen taburcu talimatı. Taslağı veteriner onaylar; onaylanan talimat değişmez, onaysızı dışarı verilmez.</summary>
public interface IDischargeService
{
    /// <summary>Talimat yoksa değeri boş döner.</summary>
    Result<DischargeInstructionView?> Get(Guid hospitalizationId);

    /// <summary>Yatış notları, süren tedaviler ve operasyondan yeni bir taslak yazar; eski taslağın yerine geçer.</summary>
    Result<DischargeInstructionView?> CreateDraft(Guid hospitalizationId);

    /// <summary>Beslenme, belirti ve bakım bölümlerini yapay zekaya yazdırır; ilaç ve tarihler yine kayıttan gelir.</summary>
    Task<Result<DischargeInstructionView?>> CreateAiDraftAsync(Guid hospitalizationId);
    Result SaveDraft(Guid id, string? text, DateOnly? checkupDate, byte[]? rowVersion);
    Result Approve(Guid id, string? text, DateOnly? checkupDate, byte[]? rowVersion);
}

internal sealed class DischargeService(ServiceContext context, DischargeAdviser adviser) : ServiceBase(context), IDischargeService
{
    public Result<DischargeInstructionView?> Get(Guid hospitalizationId) => Read(uow => Find(uow, hospitalizationId));

    private static Result<DischargeInstructionView?> Find(IUnitOfWork uow, Guid hospitalizationId)
    {
        var i = uow.Query<DischargeInstruction>().AsNoTracking().Include(x => x.Animal).Include(x => x.Customer).Include(x => x.ApprovedByVeterinarian)
            .FirstOrDefault(x => x.HospitalizationId == hospitalizationId);
        return Result<DischargeInstructionView?>.Ok(i is null ? null : new DischargeInstructionView(i.Id, i.HospitalizationId, i.Animal.Identity, i.Customer.DisplayName, i.Text,
            i.CheckupDate, i.Status, i.ApprovedByVeterinarian?.FullName, i.ApprovedAt, i.RowVersion));
    }

    public Result<DischargeInstructionView?> CreateDraft(Guid hospitalizationId) => CreateDraft(hospitalizationId, null);

    public async Task<Result<DischargeInstructionView?>> CreateAiDraftAsync(Guid hospitalizationId)
    {
        if (!adviser.IsEnabled) return Result<DischargeInstructionView?>.Fail("Yapay zeka ayarlı değil. Metin kayıtlardan hazır şablonla yazılıyor.");
        var facts = Read(uow => uow.Find<Hospitalization>(hospitalizationId) is { } stay
            ? Facts(uow, stay, PreventiveCalendar.Animals(uow, includePassive: true).First(a => a.Id == stay.AnimalId)) : null);
        if (facts is null) return Result<DischargeInstructionView?>.Fail(NotFound);
        var advice = await adviser.AdviseAsync(facts);
        return advice.IsSuccess ? CreateDraft(hospitalizationId, advice.Value) : Result<DischargeInstructionView?>.Fail(advice.Message);
    }

    private Result<DischargeInstructionView?> CreateDraft(Guid hospitalizationId, DischargeAdvice? advice)
    {
        var saved = Write(Permission.EditRecords, uow =>
        {
            if (uow.Find<Hospitalization>(hospitalizationId) is not { } stay) return Result.Fail(NotFound);
            var instruction = uow.Query<DischargeInstruction>().FirstOrDefault(i => i.HospitalizationId == hospitalizationId);
            if (instruction is { Status: DischargeInstructionStatus.Approved }) return Result.Fail("Onaylanmış talimat yeniden yazılamaz.");
            var animal = PreventiveCalendar.Animals(uow, includePassive: true).First(a => a.Id == stay.AnimalId);
            if (animal.PayingCustomer() is not { } customer) return Result.Fail("Hayvanın sahibi bulunamadı.");
            var facts = Facts(uow, stay, animal);
            if (instruction is null) uow.Add(instruction = new DischargeInstruction { HospitalizationId = stay.Id, AnimalId = animal.Id, CustomerId = customer.Id });
            (instruction.Text, instruction.CheckupDate) = (DischargeWriter.Write(facts, advice), facts.CheckupDate);
            return Result.Ok();
        });
        return saved.IsSuccess ? Get(hospitalizationId) : Result<DischargeInstructionView?>.Fail(saved.Message);
    }

    private DischargeFacts Facts(IUnitOfWork uow, Hospitalization stay, RegisteredAnimal animal)
    {
        var admitted = DateOnly.FromDateTime(stay.AdmittedAt);
        var discharged = stay.DischargedAt is { } at ? DateOnly.FromDateTime(at) : Today;
        var notes = uow.Query<HospitalizationNote>().Where(n => n.HospitalizationId == stay.Id).OrderBy(n => n.Date).ToList()
            .Select(n => n.GivenMedicines is null ? n.Note : $"{n.Note} (verilen: {n.GivenMedicines})").ToList();
        // Yatış sırasında başlayan ya da çıkışta hâlâ süren tedaviler
        var treatments = uow.Query<Treatment>().AsNoTracking().Include(t => t.StockItem).Where(t => t.AnimalId == animal.Id && t.StartsOn <= discharged).ToList()
            .Where(t => t.LastDay >= admitted).OrderBy(t => t.StartsOn).ToList();
        var medicines = treatments.Where(t => t.LastDay >= discharged)
            .Select(t => new HomeMedicine(t.StockItem.Name, t.Dose.ToAmount(t.DoseUnit), t.Route.Text(), t.TimesPerDay, t.LastDay)).ToList();
        var withdrawals = treatments.Select(t => (t.StockItem.Name, Ends: t.Withdrawal().ActiveOn(discharged))).Where(w => w.Ends != Withdrawal.None).ToList();
        var (from, to) = (admitted.AddDays(-1).ToDateTime(TimeOnly.MinValue), discharged.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var surgery = uow.Query<Surgery>().Where(s => s.AnimalId == animal.Id && s.Date >= from && s.Date < to && s.Status != SurgeryStatus.Planned)
            .OrderByDescending(s => s.Date).FirstOrDefault();
        return new DischargeFacts(animal.Kind.Text(), animal.AgeInDays(discharged).ToAgeText(), animal.Kind is not (AnimalKind.Cat or AnimalKind.Dog or AnimalKind.Exotic), discharged,
            surgery?.Type.Text(), notes, medicines, withdrawals, DischargeWriter.CheckupDate(discharged, medicines.Select(m => m.LastDay), surgery is not null));
    }

    public Result SaveDraft(Guid id, string? text, DateOnly? checkupDate, byte[]? rowVersion) =>
        Write(Permission.EditRecords, uow => Edit(uow, id, text, checkupDate, rowVersion, _ => Result.Ok("Taslak kaydedildi.")));

    public Result Approve(Guid id, string? text, DateOnly? checkupDate, byte[]? rowVersion) =>
        Write(Permission.EditRecords, uow => Edit(uow, id, text, checkupDate, rowVersion, instruction =>
        {
            if (User.CurrentUser?.VeterinarianId is not { } veterinarian) return Result.Fail("Talimatı yalnız veteriner hekim kendi oturumuyla onaylayabilir.");
            (instruction.Status, instruction.ApprovedByVeterinarianId, instruction.ApprovedAt) = (DischargeInstructionStatus.Approved, veterinarian, Now);
            return Result.Ok("Talimat onaylandı.");
        }));

    private Result Edit(IUnitOfWork uow, Guid id, string? text, DateOnly? checkupDate, byte[]? rowVersion, Func<DischargeInstruction, Result> finish)
    {
        if (uow.Find<DischargeInstruction>(id) is not { } instruction) return Result.Fail(NotFound);
        if (instruction.Status == DischargeInstructionStatus.Approved) return Result.Fail("Onaylanmış talimat değiştirilemez.");
        var validator = new Validator().Required(text, "Text", "Talimat metni", DischargeInstruction.MaxTextLength)
            .Check(checkupDate is null || checkupDate >= DateOnly.FromDateTime(instruction.CreatedAt), "CheckupDate", "Kontrol günü geçmiş bir gün olamaz.");
        if (!validator.IsValid) return validator.Fail();
        uow.ExpectVersion(instruction, rowVersion);
        (instruction.Text, instruction.CheckupDate) = (text!.Trim(), checkupDate);
        return finish(instruction);
    }
}
