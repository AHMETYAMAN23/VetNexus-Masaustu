using VetNexus.Business.People;

namespace VetNexus.Business.Clinic;

/// <summary>Bir veterinerin çalışma saatleri, izinleri ve dolu saatleri; boş zamanı bununla bulunur.</summary>
internal sealed class VeterinarianAgenda(
    IReadOnlyList<WorkingHours> workingHours, IReadOnlyList<(DateTime Start, DateTime End)> leaves, IReadOnlyList<(DateTime Start, DateTime End)> appointments)
{
    private const int StepMinutes = 15, SearchDays = 7, EnoughCandidates = 12, SuggestionCount = 3;

    /// <param name="uow">Açık iş birimi.</param>
    /// <param name="veterinarianId">Veteriner.</param>
    /// <param name="exceptAppointmentId">Düzenlenen randevu; kendi saatini dolu göstermesin diye.</param>
    public static VeterinarianAgenda Load(IUnitOfWork uow, Guid veterinarianId, Guid? exceptAppointmentId = null) => new(
        uow.Query<VeterinarianWorkingHour>().Where(h => h.VeterinarianId == veterinarianId).Select(h => new WorkingHours(h.Day, h.StartsAt, h.EndsAt)).ToList(),
        uow.Query<VeterinarianLeave>().Where(l => l.VeterinarianId == veterinarianId).Select(l => new { l.StartsAt, l.EndsAt }).ToList()
            .Select(l => (l.StartsAt, l.EndsAt)).ToList(),
        uow.Query<Appointment>().Where(a => a.VeterinarianId == veterinarianId && a.Status != AppointmentStatus.Cancelled && a.Id != exceptAppointmentId)
            .Select(a => new { a.StartsAt, a.EndsAt }).ToList().Select(a => (a.StartsAt, a.EndsAt)).ToList());

    /// <summary>Aralığın tamamı çalışma saatinde ve izin dışında mı?</summary>
    public bool IsWorking(DateTime start, DateTime end) =>
        start.Date == end.Date
        && workingHours.Any(h => h.Day == start.DayOfWeek && TimeOnly.FromDateTime(start) >= h.StartsAt && TimeOnly.FromDateTime(end) <= h.EndsAt)
        && !leaves.Any(l => Overlaps(l, start, end));

    public bool HasAppointment(DateTime start, DateTime end) => appointments.Any(a => Overlaps(a, start, end));

    /// <summary>Günün 15 dakikalık adımlarla boş başlangıç saatleri.</summary>
    public IEnumerable<DateTime> FreeStarts(DateOnly day, int minutes, DateTime notBefore)
    {
        foreach (var hours in workingHours.Where(h => h.Day == day.DayOfWeek).OrderBy(h => h.StartsAt))
            for (var start = day.ToDateTime(hours.StartsAt); start.AddMinutes(minutes) <= day.ToDateTime(hours.EndsAt); start = start.AddMinutes(StepMinutes))
                if (start >= notBefore && IsWorking(start, start.AddMinutes(minutes)) && !HasAppointment(start, start.AddMinutes(minutes)))
                    yield return start;
    }

    /// <summary>İstenen saate en yakın boş saatler; istenen günden başlayarak en çok bir hafta aranır.</summary>
    public IReadOnlyList<DateTime> NearestFree(DateTime requested, int minutes, DateTime notBefore)
    {
        var candidates = new List<DateTime>();
        for (var i = 0; i < SearchDays && candidates.Count < EnoughCandidates; i++)
            candidates.AddRange(FreeStarts(DateOnly.FromDateTime(requested).AddDays(i), minutes, notBefore));
        return candidates.OrderBy(c => (c - requested).Duration()).Take(SuggestionCount).Order().ToList();
    }

    private static bool Overlaps((DateTime Start, DateTime End) range, DateTime start, DateTime end) => range.Start < end && range.End > start;
}
