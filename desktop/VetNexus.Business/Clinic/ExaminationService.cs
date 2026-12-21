using VetNexus.Business.Ai;
using VetNexus.Business.Animals;
using VetNexus.Business.Finance;
using VetNexus.Business.Preventive;

namespace VetNexus.Business.Clinic;

public sealed record PrescriptionLine(Guid ProductId, string Product, string Dose, int Days, string Route);

public sealed record ExaminationForm
{
    public Guid? Id { get; init; }
    public Guid? AnimalId { get; init; }

    /// <summary>Muayenenin yapıldığı randevu; kaydedilince tamamlanır.</summary>
    public Guid? AppointmentId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateTime Date { get; init; }
    public string? Complaint { get; init; }
    public string? Findings { get; init; }
    public string? Diagnosis { get; init; }
    public decimal? Temperature { get; init; }

    /// <summary>Girilirse kilo ölçümü olarak da kaydedilir; yalnız yeni muayenede.</summary>
    public decimal? Weight { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<PrescriptionLine> Prescriptions { get; init; } = [];
    public byte[]? RowVersion { get; init; }
}

public sealed record ExaminationRow(
    Guid Id, DateTime Date, Guid AnimalId, string Animal, AnimalKind Kind, string Owner, string Complaint, string Findings, string Diagnosis, decimal? Temperature,
    Guid VeterinarianId, string Veterinarian, string? Notes, bool HasAppointment, IReadOnlyList<PrescriptionLine> Prescriptions);

/// <summary>Muayene kayıtları. Yeni muayene hizmet fiyatından borç yazar ve randevusunu tamamlar.</summary>
public interface IExaminationService
{
    IReadOnlyList<ExaminationRow> List(DateOnly from, DateOnly to, string? search = null, Guid? veterinarianId = null);
    Result<ExaminationForm> GetForm(Guid id);
    Result<Guid> Save(ExaminationForm form);

    /// <summary>Yanlış girilen muayeneyi siler; borcu iptal eder, randevusunu yeniden planlanmış yapar.</summary>
    Result Delete(Guid id);

    /// <summary>Reçeteye yazılabilecek ürünler.</summary>
    IReadOnlyList<LookupItem> Products();

    /// <summary>Serbest notu şikayet, bulgu, tanı ve plana ayırır; hayvanın son laboratuvar özetlerini bulgulara ekler.</summary>
    Task<Result<ExaminationDraft>> DraftAsync(string? note, Guid? animalId);
}

internal sealed class ExaminationService(ServiceContext context, ExaminationDrafter drafter) : ServiceBase(context), IExaminationService
{
    private const decimal MinTemperature = 20, MaxTemperature = 45;
    private const int MaxNoteLength = 4000, LabDays = 30, MaxLabResults = 3;

    public async Task<Result<ExaminationDraft>> DraftAsync(string? note, Guid? animalId)
    {
        if (!User.Can(Permission.EditRecords)) return Result<ExaminationDraft>.Fail("Bu işlem için yetkiniz yok.");
        var text = Clean(note);
        var validator = new Validator().Required(text, "Note", "Muayene notu", MaxNoteLength);
        if (!validator.IsValid) return validator.Fail<ExaminationDraft>();
        var laboratory = Read(uow =>
        {
            var from = Now.AddDays(-LabDays);
            return uow.Query<TestResult>().Where(t => t.AnimalId == animalId && t.Date >= from && t.Summary != "").OrderByDescending(t => t.Date).Take(MaxLabResults)
                .Select(t => new { t.Date, t.Summary }).ToList().Select(t => $"Laboratuvar ({t.Date:dd.MM.yyyy}): {t.Summary}").ToList();
        });
        return await drafter.DraftAsync(text!, string.Join(Environment.NewLine, laboratory));
    }

    public IReadOnlyList<ExaminationRow> List(DateOnly from, DateOnly to, string? search, Guid? veterinarianId) => Read(uow =>
    {
        var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return uow.Query<Examination>().AsNoTracking().Include(e => e.Animal.Farm).Include(e => e.Animal.OwnerCustomer).Include(e => e.Veterinarian)
            .Include(e => e.Prescriptions).ThenInclude(p => p.Product)
            .Where(e => e.Date >= start && e.Date < end && (veterinarianId == null || e.VeterinarianId == veterinarianId))
            .OrderByDescending(e => e.Date).ToList()
            .Select(e => new ExaminationRow(e.Id, e.Date, e.AnimalId, e.Animal.Identity, e.Animal.Kind, e.Animal.Farm?.Name ?? e.Animal.OwnerCustomer?.DisplayName ?? "",
                e.Complaint, e.Findings, e.Diagnosis, e.Temperature, e.VeterinarianId, e.Veterinarian.FullName, e.Notes, e.AppointmentId is not null, Lines(e)))
            .Where(r => string.IsNullOrWhiteSpace(search) || r.Animal.Matches(search) || r.Owner.Matches(search) || r.Diagnosis.Matches(search) || r.Complaint.Matches(search))
            .ToList();
    });

    private static List<PrescriptionLine> Lines(Examination e) =>
        e.Prescriptions.Select(p => new PrescriptionLine(p.ProductId, p.Product.Name, p.Dose, p.Days, p.Route)).OrderBy(p => p.Product).ToList();

    public IReadOnlyList<LookupItem> Products() => Read(uow => uow.Query<Product>().OrderBy(p => p.Name).Select(p => new LookupItem(p.Id, p.Name)).ToList());

    public Result<ExaminationForm> GetForm(Guid id) => Read(uow =>
        uow.Query<Examination>().AsNoTracking().Include(e => e.Prescriptions).ThenInclude(p => p.Product).FirstOrDefault(e => e.Id == id) is { } e
            ? new ExaminationForm
            {
                Id = e.Id, AnimalId = e.AnimalId, AppointmentId = e.AppointmentId, VeterinarianId = e.VeterinarianId, Date = e.Date, Complaint = e.Complaint,
                Findings = e.Findings, Diagnosis = e.Diagnosis, Temperature = e.Temperature, Notes = e.Notes, Prescriptions = Lines(e), RowVersion = e.RowVersion
            }
            : Result<ExaminationForm>.Fail(NotFound));

    public Result<Guid> Save(ExaminationForm form) => Write(Permission.EditRecords, uow =>
    {
        var isNew = form.Id is null;
        var examination = isNew ? new Examination() : uow.Query<Examination>().Include(e => e.Prescriptions).FirstOrDefault(e => e.Id == form.Id);
        if (examination is null) return Result<Guid>.Fail(NotFound);

        // Hayvan ve randevu sonradan değişmez: borç ve randevu ilk kayıtta onlara göre yazılmıştır.
        var animal = isNew ? PreventiveCalendar.Animals(uow).FirstOrDefault(a => a.Id == form.AnimalId) : uow.Find<RegisteredAnimal>(examination.AnimalId);
        var appointment = isNew ? uow.Find<Appointment>(form.AppointmentId) : null;
        var validator = new Validator()
            .Check(animal is not null, nameof(form.AnimalId), "Hayvan seçilmelidir.")
            .Check(uow.Find<Veterinarian>(form.VeterinarianId) is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.Date <= Now, nameof(form.Date), "Muayene tarihi ileri bir tarih olamaz.")
            .Check(animal is null || animal.AgeInDays(DateOnly.FromDateTime(form.Date)) >= 0, nameof(form.Date), "Muayene tarihi hayvanın doğumundan önce olamaz.")
            .Required(form.Complaint, nameof(form.Complaint), "Şikayet", 500)
            .MaxLength(form.Findings, nameof(form.Findings), "Bulgular", 4000)
            .Required(form.Diagnosis, nameof(form.Diagnosis), "Tanı", 500)
            .MaxLength(form.Notes, nameof(form.Notes), "Plan / not", 4000)
            .Check(form.Temperature is null or (>= MinTemperature and <= MaxTemperature), nameof(form.Temperature), $"Ateş {MinTemperature:0} ile {MaxTemperature:0} °C arasında olmalıdır.")
            .Check(!isNew || form.Weight is null or (> 0 and <= AnimalMeasurementService.MaxKilograms), nameof(form.Weight),
                $"Kilo 0'dan büyük ve en fazla {AnimalMeasurementService.MaxKilograms:0} olmalıdır.")
            .Check(!isNew || form.Weight is null || animal is not PoultryFlock, nameof(form.Weight), "Kanatlı partisine kilo girilmez.")
            .Check(form.Prescriptions.All(p => p.Days is >= 1 and <= Treatment.MaxDays && p.Dose.Trim().Length is > 0 and <= 100 && p.Route.Trim().Length is > 0 and <= 50),
                nameof(form.Prescriptions), $"Reçetede her ürünün dozu, yolu ve 1–{Treatment.MaxDays} arası gün sayısı olmalıdır.");
        if (isNew && form.AppointmentId is not null)
            validator.Check(appointment is { IsDeleted: false, Status: AppointmentStatus.Planned or AppointmentStatus.Arrived }, nameof(form.AppointmentId),
                    "Randevu bulunamadı ya da artık planlanmış durumda değil.")
                .Check(animal is null || appointment is null || (appointment.AnimalId is { } booked ? booked == animal.Id
                    : (animal.OwnerCustomerId ?? animal.Farm?.CustomerId) == appointment.CustomerId), nameof(form.AnimalId), "Seçilen hayvan bu randevuya ait değil.");
        if (!validator.IsValid) return validator.Fail<Guid>();

        if (isNew)
        {
            examination.AnimalId = animal!.Id;
            examination.AppointmentId = appointment?.Id;
            uow.Add(examination);
        }
        else
        {
            uow.ExpectVersion(examination, form.RowVersion);
            uow.Repository<ExaminationPrescription>().RemoveRange(examination.Prescriptions.ToList());
        }

        examination.VeterinarianId = form.VeterinarianId!.Value;
        examination.Date = form.Date;
        examination.Complaint = form.Complaint!.Trim();
        examination.Findings = form.Findings?.Trim() ?? "";
        examination.Diagnosis = form.Diagnosis!.Trim();
        examination.Temperature = form.Temperature;
        examination.Notes = Clean(form.Notes);
        foreach (var line in form.Prescriptions)
            uow.Add(new ExaminationPrescription { ExaminationId = examination.Id, ProductId = line.ProductId, Dose = line.Dose.Trim(), Days = line.Days, Route = line.Route.Trim() });
        if (!isNew) return Result<Guid>.Ok(examination.Id, "Muayene güncellendi.");

        if (form.Weight is { } weight)
            uow.Add(new WeightMeasurement { AnimalId = animal!.Id, Date = DateOnly.FromDateTime(form.Date), Kilograms = weight, VeterinarianId = examination.VeterinarianId });
        if (appointment is not null)
        {
            appointment.Status = AppointmentStatus.Completed;
            appointment.AnimalId ??= animal!.Id;
        }

        var billing = new ServiceBilling(uow, Now);
        var charge = billing.Quote(animal!, ServiceType.Examination);
        if (charge is not null) billing.Bill(charge, $"Muayene — {animal!.Identity}", SourceTypes.Examination, examination.Id, examination.VeterinarianId);
        return Result<Guid>.Ok(examination.Id, $"{animal!.Identity}: muayene kaydedildi{(charge is null ? "" : $", {charge.Amount.ToMoney()} borç yazıldı")}.");
    });

    public Result Delete(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Query<Examination>().Include(e => e.Prescriptions).FirstOrDefault(e => e.Id == id) is not { } examination) return Result.Fail(NotFound);
        if (uow.Find<Appointment>(examination.AppointmentId) is { Status: AppointmentStatus.Completed } appointment) appointment.Status = AppointmentStatus.Planned;
        new ServiceBilling(uow, Now).Cancel(SourceTypes.Examination, id, "muayene kaydı silindi");
        uow.Remove(examination);
        return Result.Ok("Muayene silindi; borcu iptal edildi.");
    });
}
