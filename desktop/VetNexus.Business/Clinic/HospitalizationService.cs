using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Clinic;

public sealed record AdmissionForm
{
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateTime AdmittedAt { get; init; }
    public string? CageNo { get; init; }
}

public sealed record InpatientNoteForm
{
    public Guid HospitalizationId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public string? Note { get; init; }
    public decimal? Temperature { get; init; }
    public string? GivenMedicines { get; init; }
}

public sealed record InpatientNoteRow(DateTime Date, string Note, decimal? Temperature, string? GivenMedicines, string Veterinarian);

public sealed record HospitalizationRow(
    Guid Id, Guid AnimalId, string Animal, AnimalKind Kind, string Owner, Guid VeterinarianId, string Veterinarian, string CageNo, DateTime AdmittedAt, DateTime? DischargedAt,
    int Days, bool HasConsent, DischargeInstructionStatus? Instruction, IReadOnlyList<InpatientNoteRow> Notes)
{
    public string Consent => HasConsent ? "İmzalı" : "Yok";
    public string InstructionText => Instruction?.Text() ?? "Yok";
}

public sealed record InpatientLists(IReadOnlyList<HospitalizationRow> Active, IReadOnlyList<HospitalizationRow> Discharged);

/// <summary>Yatan hayvanlar, takip notları ve taburcu işlemi.</summary>
public interface IHospitalizationService
{
    /// <param name="recentDays">Son kaç günde taburcu edilenlerin gösterileceği.</param>
    InpatientLists List(int recentDays = 14);
    Result<Guid> Admit(AdmissionForm form);
    Result AddNote(InpatientNoteForm form);

    /// <summary>Taburcu ücretinin açıklaması; kaydetmeden önce gösterilir.</summary>
    string DischargeSummary(Guid id, DateTime dischargedAt);
    Result Discharge(Guid id, DateTime dischargedAt);

    /// <summary>Yanlış açılan yatışı siler; notu ya da onamı olan yatış silinmez.</summary>
    Result Delete(Guid id);
}

internal sealed class HospitalizationService(ServiceContext context) : ServiceBase(context), IHospitalizationService
{
    /// <summary>Giriş günü tam ücretlidir; her 24 saatte bir gün eklenir.</summary>
    internal static int DaysBetween(DateTime admittedAt, DateTime until) => Math.Max(1, (int)(until - admittedAt).TotalDays + 1);

    public InpatientLists List(int recentDays) => Read(uow =>
    {
        var limit = Now.AddDays(-Math.Clamp(recentDays, 1, 365));
        var stays = uow.Query<Hospitalization>().AsNoTracking().Include(h => h.Animal.Farm).Include(h => h.Animal.OwnerCustomer).Include(h => h.Veterinarian)
            .Include(h => h.Notes).ThenInclude(n => n.Veterinarian).Where(h => h.DischargedAt == null || h.DischargedAt >= limit).OrderByDescending(h => h.AdmittedAt).ToList();
        var ids = stays.Select(s => s.Id).ToList();
        var signed = uow.Query<ConsentForm>().Where(c => c.HospitalizationId != null).Select(c => c.HospitalizationId!.Value).ToHashSet();
        var instructions = uow.Query<DischargeInstruction>().Where(i => ids.Contains(i.HospitalizationId)).ToDictionary(i => i.HospitalizationId, i => i.Status);
        var rows = stays.Select(h => new HospitalizationRow(h.Id, h.AnimalId, h.Animal.Identity, h.Animal.Kind, h.Animal.Farm?.Name ?? h.Animal.OwnerCustomer?.DisplayName ?? "",
            h.VeterinarianId, h.Veterinarian.FullName, h.CageNo, h.AdmittedAt, h.DischargedAt, DaysBetween(h.AdmittedAt, h.DischargedAt ?? Now), signed.Contains(h.Id),
            instructions.TryGetValue(h.Id, out var status) ? status : null,
            h.Notes.OrderByDescending(n => n.Date).Select(n => new InpatientNoteRow(n.Date, n.Note, n.Temperature, n.GivenMedicines, n.Veterinarian.FullName)).ToList())).ToList();
        return new InpatientLists(rows.Where(r => r.DischargedAt is null).ToList(), rows.Where(r => r.DischargedAt is not null).OrderByDescending(r => r.DischargedAt).ToList());
    });

    public Result<Guid> Admit(AdmissionForm form) => Write(Permission.EditRecords, uow =>
    {
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId) as Animal;
        var validator = new Validator()
            .Check(animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Required(form.CageNo, nameof(form.CageNo), "Kafes / bölme no", 20)
            .Check(form.AdmittedAt <= Now, nameof(form.AdmittedAt), "Giriş zamanı ileri bir zaman olamaz.")
            .Check(animal is null || !uow.Query<Hospitalization>().Any(h => h.AnimalId == animal.Id && h.DischargedAt == null), nameof(form.AnimalId), "Bu hayvan zaten yatışta.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        var stay = new Hospitalization { AnimalId = animal!.Id, VeterinarianId = form.VeterinarianId!.Value, AdmittedAt = form.AdmittedAt, CageNo = form.CageNo!.Trim() };
        uow.Add(stay);
        return Result<Guid>.Ok(stay.Id, $"{animal.Identity} yatışa alındı ({stay.CageNo}).");
    });

    public Result AddNote(InpatientNoteForm form) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Hospitalization>(form.HospitalizationId) is not { } stay) return Result.Fail(NotFound);
        if (stay.DischargedAt is not null) return Result.Fail("Taburcu edilmiş yatışa not eklenemez.");
        var validator = new Validator().Required(form.Note, nameof(form.Note), "Not", 2000).MaxLength(form.GivenMedicines, nameof(form.GivenMedicines), "Verilen ilaçlar", 500)
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Temperature is null or (>= 20 and <= 45), nameof(form.Temperature), "Ateş 20 ile 45 °C arasında olmalıdır.");
        if (!validator.IsValid) return validator.Fail();
        uow.Add(new HospitalizationNote
        {
            HospitalizationId = stay.Id, Date = Now, Note = form.Note!.Trim(), Temperature = form.Temperature, GivenMedicines = Clean(form.GivenMedicines),
            VeterinarianId = form.VeterinarianId!.Value
        });
        return Result.Ok("Takip notu eklendi.");
    });

    private static (int Days, ServiceCharge? Charge) Price(IUnitOfWork uow, DateTime now, Hospitalization stay, DateTime dischargedAt)
    {
        var animal = PreventiveCalendar.Animals(uow).IgnoreQueryFilters().First(a => a.Id == stay.AnimalId);
        var (days, billing) = (DaysBetween(stay.AdmittedAt, dischargedAt), new ServiceBilling(uow, now));
        return (days, billing.ChargeFor(animal, days * (billing.FindPrice(animal.Kind.Group(), ServiceType.Hospitalization) ?? 0)));
    }

    public string DischargeSummary(Guid id, DateTime dischargedAt) => Read(uow =>
    {
        if (uow.Find<Hospitalization>(id) is not { } stay) return NotFound;
        if (dischargedAt < stay.AdmittedAt) return "Çıkış zamanı girişten önce olamaz.";
        var (days, charge) = Price(uow, Now, stay, dischargedAt);
        return charge is null ? $"{days} günlük yatış. Fiyat tanımlı olmadığı için borç yazılmayacak."
            : $"{days} günlük yatış: {charge.Customer.DisplayName} hesabına {charge.Amount.ToMoney()} borç yazılır (vade {charge.DueDate.ToText()}).";
    });

    public Result Discharge(Guid id, DateTime dischargedAt) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Hospitalization>(id) is not { } stay) return Result.Fail(NotFound);
        if (stay.DischargedAt is not null) return Result.Fail("Hayvan zaten taburcu edilmiş.");
        var validator = new Validator().Check(dischargedAt >= stay.AdmittedAt, "DischargedAt", "Çıkış zamanı girişten önce olamaz.")
            .Check(dischargedAt <= Now, "DischargedAt", "Çıkış zamanı ileri bir zaman olamaz.");
        if (!validator.IsValid) return validator.Fail();
        stay.DischargedAt = dischargedAt;
        var (days, charge) = Price(uow, Now, stay, dischargedAt);
        var identity = uow.Query<RegisteredAnimal>().IgnoreQueryFilters().First(a => a.Id == stay.AnimalId).Identity;
        if (charge is not null) new ServiceBilling(uow, Now).Bill(charge, $"Yatış ücreti ({days} gün) — {identity}", SourceTypes.Hospitalization, id, stay.VeterinarianId);
        return Result.Ok($"{identity} taburcu edildi{(charge is null ? "" : $", {charge.Amount.ToMoney()} borç yazıldı")}.");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Hospitalization>(id) is not { } stay) return Result.Fail(NotFound);
        if (stay.DischargedAt is not null) return Result.Fail("Taburcu edilmiş yatış silinemez.");
        if (uow.Query<HospitalizationNote>().Any(n => n.HospitalizationId == id) || uow.Query<ConsentForm>().Any(c => c.HospitalizationId == id)
            || uow.Query<DischargeInstruction>().Any(i => i.HospitalizationId == id))
            return Result.Fail("Notu, onamı ya da talimatı olan yatış silinemez; hayvanı taburcu edin.");
        uow.Remove(stay);
        return Result.Ok("Yatış kaydı silindi.");
    });
}
