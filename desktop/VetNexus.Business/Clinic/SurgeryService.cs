using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Clinic;

public sealed record SurgeryForm
{
    public Guid? Id { get; init; }
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateTime Date { get; init; }
    public SurgeryType Type { get; init; }
    public string? AnaesthesiaMethod { get; init; }
    public int AsaClass { get; init; } = 1;
    public byte[]? RowVersion { get; init; }
}

public sealed record SurgeryResultForm(Guid Id, int DurationMinutes, string? Complications, string? DischargeNote);

public sealed record SurgeryRow(
    Guid Id, DateTime Date, Guid AnimalId, string Animal, AnimalKind Kind, string Owner, SurgeryType Type, Guid VeterinarianId, string Veterinarian, string AnaesthesiaMethod,
    int AsaClass, int DurationMinutes, SurgeryStatus Status, DateTime? StartedAt, bool HasConsent, string? EmergencyReason, string? Complications, string? DischargeNote)
{
    public string Consent => HasConsent ? "İmzalı" : EmergencyReason is not null ? "Acil, sonradan alınacak" : "Yok";
    public bool NeedsConsent => !HasConsent && Status != SurgeryStatus.Planned;
}

/// <summary>Operasyonlar: planlandı → başladı → tamamlandı. Borç, operasyon tamamlanınca yazılır.</summary>
public interface ISurgeryService
{
    IReadOnlyList<SurgeryRow> List(DateOnly from, DateOnly to, string? search = null);
    Result<SurgeryForm> GetForm(Guid id);
    Result<Guid> Save(SurgeryForm form);

    /// <summary>İmzalı onam yoksa yalnız gerekçeli "acil" işaretiyle başlar.</summary>
    Result Start(Guid id, string? emergencyReason = null);

    /// <summary>Sonucu kaydeder; ilk kayıtta operasyonu tamamlar ve ücretini borç yazar.</summary>
    Result SaveResult(SurgeryResultForm form);
    Result Delete(Guid id);
}

internal sealed class SurgeryService(ServiceContext context) : ServiceBase(context), ISurgeryService
{
    private const int MinReasonLength = 10;

    public IReadOnlyList<SurgeryRow> List(DateOnly from, DateOnly to, string? search) => Read(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var surgeries = uow.Query<Surgery>().AsNoTracking().Include(s => s.Animal.Farm).Include(s => s.Animal.OwnerCustomer).Include(s => s.Veterinarian)
            .Where(s => s.Date >= start && s.Date < end).OrderBy(s => s.Date).ToList();
        var signed = uow.Query<ConsentForm>().Where(c => c.SurgeryId != null).Select(c => c.SurgeryId!.Value).ToHashSet();
        return surgeries.Select(s => new SurgeryRow(s.Id, s.Date, s.AnimalId, s.Animal.Identity, s.Animal.Kind, s.Animal.Farm?.Name ?? s.Animal.OwnerCustomer?.DisplayName ?? "",
                s.Type, s.VeterinarianId, s.Veterinarian.FullName, s.AnaesthesiaMethod, s.AsaClass, s.DurationMinutes, s.Status, s.StartedAt, signed.Contains(s.Id),
                s.EmergencyReason, s.Complications, s.DischargeNote))
            .Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Owner.Matches(search) || r.Veterinarian.Matches(search)).ToList();
    });

    public Result<SurgeryForm> GetForm(Guid id) => Read(uow => uow.Find<Surgery>(id) is { } s
        ? new SurgeryForm
        {
            Id = s.Id, AnimalId = s.AnimalId, VeterinarianId = s.VeterinarianId, Date = s.Date, Type = s.Type, AnaesthesiaMethod = s.AnaesthesiaMethod, AsaClass = s.AsaClass,
            RowVersion = s.RowVersion
        }
        : Result<SurgeryForm>.Fail(NotFound));

    public Result<Guid> Save(SurgeryForm form) => Write(Permission.EditRecords, uow =>
    {
        var surgery = form.Id is null ? new Surgery() : uow.Find<Surgery>(form.Id);
        if (surgery is null) return Result<Guid>.Fail(NotFound);
        if (surgery.Status != SurgeryStatus.Planned) return Result<Guid>.Fail("Yalnız planlanmış operasyon değiştirilebilir.");
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId) as Animal;
        var veterinarian = uow.Find<Veterinarian>(form.VeterinarianId);
        var validator = new Validator()
            .Check(animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(veterinarian is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(animal is null || veterinarian is null || veterinarian.Specialties.HasFlag(animal.Kind.Group()), nameof(form.VeterinarianId),
                $"Dr. {veterinarian?.FullName} bu hayvan türünde uzman değil.")
            .Required(form.AnaesthesiaMethod, nameof(form.AnaesthesiaMethod), "Anestezi yöntemi", 100)
            .Range(form.AsaClass, 1, 5, nameof(form.AsaClass), "ASA sınıfı")
            .Check(form.Id is not null || form.Date.Date >= Now.Date, nameof(form.Date), "Operasyon geçmiş bir güne planlanamaz.")
            .Check(form.Type != SurgeryType.Neutering || animal is not Pet { IsNeutered: true }, nameof(form.Type), "Hayvan zaten kısırlaştırılmış.")
            .Check(form.Type != SurgeryType.Caesarean || animal is null || animal.Sex == Sex.Female, nameof(form.Type), "Sezaryen yalnız dişi hayvana planlanabilir.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        if (form.Id is null) uow.Add(surgery);
        else uow.ExpectVersion(surgery, form.RowVersion);
        // İmzalanmış onam başka hayvana ya da işleme taşınamaz.
        if (form.Id is not null && (surgery.AnimalId != animal!.Id || surgery.Type != form.Type) && uow.Query<ConsentForm>().Any(c => c.SurgeryId == surgery.Id))
            return Result<Guid>.Fail("Onam formu imzalandığı için hayvan ve operasyon türü değiştirilemez.");
        (surgery.AnimalId, surgery.VeterinarianId, surgery.Date, surgery.Type) = (animal!.Id, veterinarian!.Id, form.Date, form.Type);
        (surgery.AnaesthesiaMethod, surgery.AsaClass) = (form.AnaesthesiaMethod!.Trim(), form.AsaClass);
        return Result<Guid>.Ok(surgery.Id, $"{animal.Identity}: {form.Type.Text().ToLower(Formatting.Turkish)} operasyonu planlandı.");
    });

    public Result Start(Guid id, string? emergencyReason) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Surgery>(id) is not { } surgery) return Result.Fail(NotFound);
        if (surgery.Status != SurgeryStatus.Planned) return Result.Fail("Operasyon zaten başlatılmış.");
        var hasConsent = uow.Query<ConsentForm>().Any(c => c.SurgeryId == id);
        var reason = Clean(emergencyReason);
        if (!hasConsent && reason is null) return Result.Fail("Onam formu imzalanmadan operasyon başlatılamaz. Acilse gerekçesini yazarak başlatın.");
        if (!hasConsent && reason!.Length is < MinReasonLength or > 500)
            return new Validator().Check(false, "EmergencyReason", $"Acil gerekçesi {MinReasonLength} ile 500 karakter arasında olmalıdır.").Fail();
        (surgery.Status, surgery.StartedAt) = (SurgeryStatus.Started, Now);
        surgery.StartedByVeterinarianId = User.CurrentUser?.VeterinarianId ?? surgery.VeterinarianId;
        (surgery.IsEmergencyWithoutConsent, surgery.EmergencyReason) = (!hasConsent, hasConsent ? null : reason);
        return Result.Ok(hasConsent ? "Operasyon başladı." : "Operasyon acil olarak başladı; onam formunu sonradan imzalatın.");
    });

    public Result SaveResult(SurgeryResultForm form) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Surgery>(form.Id) is not { } surgery) return Result.Fail(NotFound);
        if (surgery.Status == SurgeryStatus.Planned) return Result.Fail("Başlatılmamış operasyonun sonucu kaydedilemez.");
        var validator = new Validator().Range(form.DurationMinutes, 1, 1440, nameof(form.DurationMinutes), "Süre (dakika)")
            .MaxLength(form.Complications, nameof(form.Complications), "Komplikasyon", 1000).MaxLength(form.DischargeNote, nameof(form.DischargeNote), "Bakım notu", 2000);
        if (!validator.IsValid) return validator.Fail();
        (surgery.DurationMinutes, surgery.Complications, surgery.DischargeNote) = (form.DurationMinutes, Clean(form.Complications), Clean(form.DischargeNote));
        if (surgery.Status == SurgeryStatus.Completed) return Result.Ok("Operasyon sonucu güncellendi.");

        surgery.Status = SurgeryStatus.Completed;
        var animal = PreventiveCalendar.Animals(uow, includePassive: true).First(a => a.Id == surgery.AnimalId);
        if (surgery.Type == SurgeryType.Neutering && uow.Find<RegisteredAnimal>(surgery.AnimalId) is Pet pet)
            (pet.IsNeutered, pet.NeuteredOn) = (true, DateOnly.FromDateTime(surgery.StartedAt ?? surgery.Date));
        var billing = new ServiceBilling(uow, Now);
        var charge = billing.Quote(animal, ServiceType.Surgery);
        if (charge is not null) billing.Bill(charge, $"Operasyon: {surgery.Type.Text()} — {animal.Identity}", SourceTypes.Surgery, surgery.Id, surgery.VeterinarianId);
        var checkup = DischargeWriter.CheckupDate(Today, [], hadSurgery: true);
        return Result.Ok($"Operasyon tamamlandı{(charge is null ? "" : $", {charge.Amount.ToMoney()} borç yazıldı")}. Kontrol günü: {checkup.ToText()}.");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Surgery>(id) is not { } surgery) return Result.Fail(NotFound);
        if (surgery.Status != SurgeryStatus.Planned) return Result.Fail("Başlamış operasyon silinemez.");
        if (uow.Query<ConsentForm>().Any(c => c.SurgeryId == id)) return Result.Fail("Onam formu imzalanmış operasyon silinemez; tarihini değiştirebilirsiniz.");
        uow.Remove(surgery);
        return Result.Ok("Planlanan operasyon silindi.");
    });
}
