using VetNexus.Business.Ai;
namespace VetNexus.Business.Clinic;

/// <summary>Randevular: haftalık takvim, müsaitlik denetimi ve boş saat önerisi.</summary>
public interface IAppointmentService
{
    /// <summary>Verilen günün haftası (pazartesiden pazara), iptal edilenler dahil.</summary>
    WeekSchedule Week(DateOnly day, Guid? veterinarianId = null);

    Result<AppointmentForm> GetForm(Guid id);

    /// <summary>Yeni randevu yazar ya da planlanmış randevuyu değiştirir (erteleme ve veteriner değişikliği dahil).</summary>
    Result<Guid> Save(AppointmentForm form);
    Result Cancel(Guid id, string? reason);

    /// <summary>Üreticinin randevu talebini onaylar; randevu planlanmış olur.</summary>
    Result Confirm(Guid id);

    Availability CheckAvailability(Guid veterinarianId, DateTime startsAt, int minutes, Guid? exceptAppointmentId = null);

    /// <summary>O gün boş saati olan ve hayvanın türüne bakan veterinerler; hayvan seçilmemişse hepsi.</summary>
    IReadOnlyList<SuitableVeterinarian> SuitableVeterinarians(Guid? animalId, DateOnly day, int minutes);

    /// <summary>Şikayetten aciliyet ve süre önerir; kayıt yazmaz.</summary>
    Task<Result<TriageAdvice>> AdviseAsync(string? complaint, Guid? animalId);
}

internal sealed class AppointmentService(ServiceContext context, TriageAdviser adviser) : ServiceBase(context), IAppointmentService
{
    public async Task<Result<TriageAdvice>> AdviseAsync(string? complaint, Guid? animalId)
    {
        if (!User.Can(Permission.EditRecords)) return Result<TriageAdvice>.Fail("Bu işlem için yetkiniz yok.");
        var text = Clean(complaint);
        var validator = new Validator().Required(text, nameof(AppointmentForm.Complaint), "Şikayet", 500);
        if (!validator.IsValid) return validator.Fail<TriageAdvice>();
        var kind = animalId is { } id ? Read(uow => uow.Find<RegisteredAnimal>(id))?.Kind.Text() : null;
        return Result<TriageAdvice>.Ok(await adviser.AdviseAsync(text!, kind ?? "belirtilmedi"));
    }

    public WeekSchedule Week(DateOnly day, Guid? veterinarianId) => Read(uow =>
    {
        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var (from, to, sunday) = (monday.ToDateTime(TimeOnly.MinValue), monday.AddDays(7).ToDateTime(TimeOnly.MinValue), monday.AddDays(6));
        var appointments = uow.Query<Appointment>().AsNoTracking().Include(a => a.Customer).Include(a => a.Animal).Include(a => a.Veterinarian)
            .Where(a => a.StartsAt < to && a.EndsAt > from && (veterinarianId == null || a.VeterinarianId == veterinarianId))
            .OrderBy(a => a.StartsAt).ToList()
            .Select(a => new AppointmentRow(a.Id, a.StartsAt, a.EndsAt, a.CustomerId, a.Customer.DisplayName, a.Customer.Phone, a.AnimalId, a.Animal?.Identity,
                a.VeterinarianId, a.Veterinarian.FullName, a.Veterinarian.CalendarColor, a.Complaint, a.Urgency, a.IsFieldVisit, a.Status, a.CancelReason)).ToList();
        var tasks = uow.Query<SyncProtocolTask>().AsNoTracking().Include(t => t.Run.Animal).Include(t => t.Run.Veterinarian)
            .Where(t => !t.IsCompleted && t.Date >= monday && t.Date <= sunday && (veterinarianId == null || t.Run.VeterinarianId == veterinarianId))
            .OrderBy(t => t.Date).ThenBy(t => t.Order).ToList()
            .Select(t => new ProtocolTaskRow(t.Id, t.Date, t.Run.ProtocolName, t.Run.Animal.Identity, t.Description, t.Run.Veterinarian.FullName, t.Date < Today)).ToList();
        return new WeekSchedule(monday, appointments, tasks);
    });

    public Result<AppointmentForm> GetForm(Guid id) => Read(uow => uow.Find<Appointment>(id) is { IsDeleted: false } a
        ? new AppointmentForm
        {
            Id = a.Id, CustomerId = a.CustomerId, AnimalId = a.AnimalId, VeterinarianId = a.VeterinarianId, StartsAt = a.StartsAt,
            Minutes = (int)(a.EndsAt - a.StartsAt).TotalMinutes, Complaint = a.Complaint, Urgency = a.Urgency, IsFieldVisit = a.IsFieldVisit, RowVersion = a.RowVersion
        }
        : Result<AppointmentForm>.Fail(NotFound));

    public Result<Guid> Save(AppointmentForm form) => Write(Permission.EditRecords, uow =>
    {
        var appointment = form.Id is { } id ? uow.Find<Appointment>(id) : new Appointment();
        if (appointment is not { IsDeleted: false }) return Result<Guid>.Fail(NotFound);
        if (Locked(appointment) is { } locked) return Result<Guid>.Fail(locked);

        var veterinarian = uow.Find<Veterinarian>(form.VeterinarianId);
        var animal = uow.Find<RegisteredAnimal>(form.AnimalId);
        var farm = uow.Find<Farm>(animal?.FarmId);
        var endsAt = form.StartsAt.AddMinutes(form.Minutes);
        var isMoved = form.Id is null || appointment.StartsAt != form.StartsAt || appointment.EndsAt != endsAt || appointment.VeterinarianId != form.VeterinarianId;
        var validator = new Validator()
            .Check(uow.Find<Customer>(form.CustomerId) is { IsDeleted: false }, nameof(form.CustomerId), "Müşteri seçilmelidir.")
            .Check(veterinarian is { IsDeleted: false }, nameof(form.VeterinarianId), "Veteriner seçilmelidir.")
            .Check(form.AnimalId is null || animal is { IsDeleted: false }, nameof(form.AnimalId), "Hayvan bulunamadı ya da kayıttan çıkarılmış.")
            .Check(animal is null || (animal.OwnerCustomerId ?? farm?.CustomerId) == form.CustomerId, nameof(form.AnimalId), "Seçilen hayvan bu müşteriye ait değil.")
            .Check(!string.IsNullOrWhiteSpace(form.Complaint), nameof(form.Complaint), "Şikayet açıklaması giriniz.")
            .MaxLength(form.Complaint, nameof(form.Complaint), "Şikayet", 500)
            .Check(form.Minutes is >= AppointmentForm.MinMinutes and <= AppointmentForm.MaxMinutes, nameof(form.Minutes), "Randevu süresi 10-480 dakika arasında olmalıdır.")
            .Check(!isMoved || form.StartsAt >= Now, nameof(form.StartsAt), "Randevu zamanı geçmiş bir tarih olamaz.");
        if (!validator.IsValid) return validator.Fail<Guid>();
        if (isMoved)
        {
            var agenda = VeterinarianAgenda.Load(uow, veterinarian!.Id, form.Id);
            validator.Check(agenda.IsWorking(form.StartsAt, endsAt), nameof(form.StartsAt), $"Dr. {veterinarian.FullName} bu saatte müsait değil veya izinli.")
                .Check(!agenda.HasAppointment(form.StartsAt, endsAt), nameof(form.StartsAt), $"Dr. {veterinarian.FullName} için bu saatte başka bir randevu var.");
            if (!validator.IsValid) return validator.Fail<Guid>();
        }

        if (form.Id is null) uow.Add(appointment);
        else uow.ExpectVersion(appointment, form.RowVersion);
        appointment.CustomerId = form.CustomerId!.Value;
        appointment.AnimalId = form.AnimalId;
        appointment.VeterinarianId = veterinarian!.Id;
        appointment.StartsAt = form.StartsAt;
        appointment.EndsAt = endsAt;
        appointment.Complaint = form.Complaint!.Trim();
        appointment.Urgency = form.Urgency;
        appointment.IsFieldVisit = form.IsFieldVisit;
        return Result<Guid>.Ok(appointment.Id, form.Id is null
            ? $"Randevu oluşturuldu: {form.StartsAt.ToText()}, Dr. {veterinarian.FullName}."
            : $"Randevu güncellendi: {form.StartsAt.ToText()}, Dr. {veterinarian.FullName}.");
    });

    public Result Cancel(Guid id, string? reason) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Appointment>(id) is not { IsDeleted: false } appointment) return Result.Fail(NotFound);
        if (Locked(appointment) is { } locked) return Result.Fail(locked);
        var validator = new Validator().Required(reason, "Reason", "İptal nedeni", 300);
        if (!validator.IsValid) return validator.Fail();
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelReason = reason!.Trim();
        return Result.Ok("Randevu iptal edildi.");
    });

    public Result Confirm(Guid id) => Write(Permission.EditRecords, uow =>
    {
        if (uow.Find<Appointment>(id) is not { IsDeleted: false } appointment) return Result.Fail(NotFound);
        if (appointment.Status != AppointmentStatus.Requested) return Result.Fail($"Yalnız onay bekleyen talep onaylanabilir; bu randevunun durumu: {appointment.Status.Text()}.");
        if (appointment.StartsAt < Now) return Result.Fail("Talep edilen saat geçti. Önce randevuyu yeni bir saate taşıyın.");
        appointment.Status = AppointmentStatus.Planned;
        return Result.Ok($"Randevu talebi onaylandı: {appointment.StartsAt.ToText()}.");
    });

    private static string? Locked(Appointment appointment) => appointment.Status is AppointmentStatus.Planned or AppointmentStatus.Requested
        ? null
        : $"Yalnız planlanmış randevu ya da onay bekleyen talep değiştirilebilir; bu randevunun durumu: {appointment.Status.Text()}.";

    public Availability CheckAvailability(Guid veterinarianId, DateTime startsAt, int minutes, Guid? exceptAppointmentId) => Read(uow =>
    {
        var agenda = VeterinarianAgenda.Load(uow, veterinarianId, exceptAppointmentId);
        var endsAt = startsAt.AddMinutes(minutes);
        var problem = startsAt < Now ? "Seçilen saat geçmişte kaldı."
            : !agenda.IsWorking(startsAt, endsAt) ? "Veteriner bu saatte çalışmıyor ya da izinli."
            : agenda.HasAppointment(startsAt, endsAt) ? "Veteriner bu saatte dolu."
            : null;
        if (problem is null) return new Availability(true, "Bu saat uygun.", []);
        var suggestions = agenda.NearestFree(startsAt < Now ? Now : startsAt, minutes, Now);
        return new Availability(false, problem + (suggestions.Count == 0 ? " Önündeki bir haftada bu süreye uygun boş saat yok." : " En yakın boş saatler:"), suggestions);
    });

    public IReadOnlyList<SuitableVeterinarian> SuitableVeterinarians(Guid? animalId, DateOnly day, int minutes) => Read(uow =>
    {
        var group = uow.Find<RegisteredAnimal>(animalId)?.Kind.Group();
        return uow.Query<Veterinarian>().AsNoTracking().ToList().Where(v => group is not { } g || v.Specialties.HasFlag(g))
            .Select(v => (Vet: v, Free: VeterinarianAgenda.Load(uow, v.Id).FreeStarts(day, minutes, Now).Select(f => (DateTime?)f).FirstOrDefault()))
            .Where(v => v.Free is not null).Select(v => new SuitableVeterinarian(v.Vet.Id, v.Vet.FullName, v.Free!.Value))
            .OrderBy(v => v.FirstFree).ThenBy(v => v.FullName).ToList();
    });
}
