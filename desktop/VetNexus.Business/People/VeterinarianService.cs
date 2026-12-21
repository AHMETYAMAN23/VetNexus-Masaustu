using System.Text.RegularExpressions;

namespace VetNexus.Business.People;

public interface IVeterinarianService
{
    IReadOnlyList<VeterinarianRow> List(string? search = null, AnimalGroup? specialty = null, bool includeInactive = false);

    /// <summary>Seçim listeleri için aktif veterinerler.</summary>
    IReadOnlyList<LookupItem> Lookup();

    Result<VeterinarianForm> GetForm(Guid id);
    Result<Guid> Save(VeterinarianForm form);

    /// <summary>İleri tarihli planlı randevusu olan veteriner pasifleştirilemez.</summary>
    Result Deactivate(Guid id);
    Result Activate(Guid id);

    Result<WorkSchedule> GetSchedule(Guid id);
    Result SaveSchedule(Guid id, WorkSchedule schedule);

    IReadOnlyList<LeaveRow> ListLeaves(Guid id);
    Result AddLeave(Guid id, DateTime startsAt, DateTime endsAt, string reason);
    Result RemoveLeave(Guid leaveId);
}

internal sealed partial class VeterinarianService(ServiceContext context) : ServiceBase(context), IVeterinarianService
{
    private const int MinDailyMinutes = 60;
    private const int MaxDailyMinutes = 900;
    private const AnimalGroup AllGroups = AnimalGroup.Cattle | AnimalGroup.SmallRuminant | AnimalGroup.Poultry
                                          | AnimalGroup.Horse | AnimalGroup.Pet | AnimalGroup.Exotic;

    public IReadOnlyList<VeterinarianRow> List(string? search, AnimalGroup? specialty, bool includeInactive) => Read(uow =>
    {
        var query = includeInactive ? uow.QueryAll<Veterinarian>() : uow.Query<Veterinarian>();
        if (specialty is { } group) query = query.Where(v => (v.Specialties & group) != 0);
        var rows = query.AsNoTracking().OrderBy(v => v.IsDeleted).ThenBy(v => v.FirstName).ThenBy(v => v.LastName).ToList()
            .Select(v => new VeterinarianRow(v.Id, v.FullName, v.DiplomaNo, v.Phone, v.Email, v.Specialties, v.CalendarColor,
                v.WorksInField, v.DailyWorkMinutes, !v.IsDeleted));
        return rows.Where(r => r.FullName.Matches(search) || r.DiplomaNo.Matches(search) || r.Phone.Matches(search)).ToList();
    });

    public IReadOnlyList<LookupItem> Lookup() => List(null, null, false).Select(v => new LookupItem(v.Id, v.FullName)).ToList();

    public Result<VeterinarianForm> GetForm(Guid id) => Read(uow => uow.Find<Veterinarian>(id) is not { IsDeleted: false } v
        ? Result<VeterinarianForm>.Fail(NotFound)
        : new VeterinarianForm
        {
            Id = v.Id, FirstName = v.FirstName, LastName = v.LastName, DiplomaNo = v.DiplomaNo, Phone = v.Phone, Email = v.Email,
            Specialties = v.Specialties, CalendarColor = v.CalendarColor, WorksInField = v.WorksInField, RowVersion = v.RowVersion
        });

    public Result<Guid> Save(VeterinarianForm form)
    {
        var phone = form.Phone.Replace(" ", "");
        var validator = new Validator()
            .Required(form.FirstName, nameof(form.FirstName), "Ad", 100)
            .Required(form.LastName, nameof(form.LastName), "Soyad", 100)
            .Required(form.DiplomaNo, nameof(form.DiplomaNo), "Diploma no", 50)
            .Phone(phone, nameof(form.Phone))
            .Email(form.Email, nameof(form.Email)).MaxLength(form.Email, nameof(form.Email), "E-posta", 100)
            .Check((form.Specialties & AllGroups) != 0, nameof(form.Specialties), "En az bir uzmanlık alanı seçilmelidir.")
            .Check(ColorPattern().IsMatch(form.CalendarColor), nameof(form.CalendarColor), "Takvim rengi #RRGGBB biçiminde olmalıdır.");

        return Write(Permission.EditVeterinarians, uow =>
        {
            if (!validator.IsValid) return validator.Fail<Guid>();
            var diplomaNo = form.DiplomaNo.Trim();
            if (uow.QueryAll<Veterinarian>().Any(v => v.DiplomaNo == diplomaNo && v.Id != form.Id))
                return validator.Check(false, nameof(form.DiplomaNo), $"'{diplomaNo}' diploma numarası başka bir veterinerde kayıtlı.").Fail<Guid>();

            Veterinarian vet;
            if (form.Id is { } id)
            {
                if (uow.Find<Veterinarian>(id) is not { IsDeleted: false } existing) return Result<Guid>.Fail(NotFound);
                vet = existing;
                uow.ExpectVersion(vet, form.RowVersion);
            }
            else
            {
                uow.Add(vet = new Veterinarian());
            }

            vet.FirstName = form.FirstName.Trim();
            vet.LastName = form.LastName.Trim();
            vet.DiplomaNo = diplomaNo;
            vet.Phone = phone;
            vet.Email = Clean(form.Email);
            vet.Specialties = form.Specialties & AllGroups;
            vet.CalendarColor = form.CalendarColor.ToUpperInvariant();
            vet.WorksInField = form.WorksInField;
            return Result<Guid>.Ok(vet.Id, form.Id is null ? "Veteriner eklendi." : "Veteriner güncellendi.");
        });
    }

    public Result Deactivate(Guid id) => Write(Permission.EditVeterinarians, uow =>
    {
        if (uow.Find<Veterinarian>(id) is not { IsDeleted: false } vet) return Result.Fail(NotFound);
        var upcoming = uow.Query<Appointment>()
            .Count(a => a.VeterinarianId == id && a.Status == AppointmentStatus.Planned && a.StartsAt > Now);
        if (upcoming > 0)
            return Result.Fail($"Dr. {vet.FullName} için {upcoming} ileri tarihli randevu var; önce randevuları başka veterinere aktarın.");
        vet.IsDeleted = true;
        return Result.Ok("Veteriner pasifleştirildi.");
    });

    public Result Activate(Guid id) => Write(Permission.EditVeterinarians, uow =>
    {
        if (uow.Find<Veterinarian>(id) is not { } vet) return Result.Fail(NotFound);
        vet.IsDeleted = false;
        return Result.Ok("Veteriner yeniden aktifleştirildi.");
    });

    public Result<WorkSchedule> GetSchedule(Guid id) => Read(uow =>
    {
        if (uow.Find<Veterinarian>(id) is not { } vet) return Result<WorkSchedule>.Fail(NotFound);
        var days = uow.Query<VeterinarianWorkingHour>().Where(h => h.VeterinarianId == id).AsNoTracking().ToList()
            .Select(h => new WorkingHours(h.Day, h.StartsAt, h.EndsAt)).ToList();
        return new WorkSchedule(vet.DailyWorkMinutes, days);
    });

    public Result SaveSchedule(Guid id, WorkSchedule schedule)
    {
        var validator = new Validator().Check(schedule.DailyWorkMinutes is >= MinDailyMinutes and <= MaxDailyMinutes,
            nameof(schedule.DailyWorkMinutes), "Günlük çalışma süresi 1–15 saat arasında olmalıdır.");
        if (schedule.Days.FirstOrDefault(d => d.EndsAt <= d.StartsAt) is { } invalid)
            validator.Check(false, nameof(schedule.Days), $"{invalid.Day.ToText()}: bitiş saati başlangıçtan sonra olmalıdır.");
        validator.Check(schedule.Days.DistinctBy(d => d.Day).Count() == schedule.Days.Count, nameof(schedule.Days), "Aynı gün iki kez girilemez.");

        return Write(Permission.EditVeterinarians, uow =>
        {
            if (!validator.IsValid) return validator.Fail();
            if (uow.Find<Veterinarian>(id) is not { IsDeleted: false } vet) return Result.Fail(NotFound);
            vet.DailyWorkMinutes = schedule.DailyWorkMinutes;
            uow.Repository<VeterinarianWorkingHour>().RemoveRange(uow.Query<VeterinarianWorkingHour>().Where(h => h.VeterinarianId == id).ToList());
            uow.Repository<VeterinarianWorkingHour>().AddRange(schedule.Days.Select(d => new VeterinarianWorkingHour
            {
                VeterinarianId = id, Day = d.Day, StartsAt = d.StartsAt, EndsAt = d.EndsAt
            }));
            return Result.Ok("Çalışma saatleri kaydedildi.");
        });
    }

    public IReadOnlyList<LeaveRow> ListLeaves(Guid id) => Read(uow => uow.Query<VeterinarianLeave>()
        .Where(l => l.VeterinarianId == id).OrderByDescending(l => l.StartsAt)
        .Select(l => new LeaveRow(l.Id, l.StartsAt, l.EndsAt, l.Reason)).ToList());

    public Result AddLeave(Guid id, DateTime startsAt, DateTime endsAt, string reason)
    {
        var validator = new Validator()
            .Check(endsAt > startsAt, "EndsAt", "Bitiş tarihi başlangıçtan sonra olmalıdır.")
            .Required(reason, "Reason", "Neden", 200);
        return Write(Permission.EditVeterinarians, uow =>
        {
            if (!validator.IsValid) return validator.Fail();
            if (uow.Find<Veterinarian>(id) is not { IsDeleted: false }) return Result.Fail(NotFound);
            uow.Add(new VeterinarianLeave { VeterinarianId = id, StartsAt = startsAt, EndsAt = endsAt, Reason = reason.Trim() });
            return Result.Ok("İzin kaydedildi.");
        });
    }

    public Result RemoveLeave(Guid leaveId) => Write(Permission.EditVeterinarians, uow =>
    {
        if (uow.Find<VeterinarianLeave>(leaveId) is not { } leave) return Result.Fail(NotFound);
        uow.Remove(leave);
        return Result.Ok("İzin silindi.");
    });

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")] private static partial Regex ColorPattern();
}
