namespace VetNexus.Business.Clinic;

public sealed record AppointmentForm
{
    public const int DefaultMinutes = 30, MinMinutes = 10, MaxMinutes = 480;

    public Guid? Id { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? AnimalId { get; init; }
    public Guid? VeterinarianId { get; init; }
    public DateTime StartsAt { get; init; }
    public int Minutes { get; init; } = DefaultMinutes;
    public string? Complaint { get; init; }
    public Urgency Urgency { get; init; } = Urgency.Normal;
    public bool IsFieldVisit { get; init; }
    public byte[]? RowVersion { get; init; }
}

public sealed record AppointmentRow(
    Guid Id, DateTime StartsAt, DateTime EndsAt, Guid CustomerId, string Customer, string Phone, Guid? AnimalId, string? Animal, Guid VeterinarianId,
    string Veterinarian, string Color, string Complaint, Urgency Urgency, bool IsFieldVisit, AppointmentStatus Status, string? CancelReason)
{
    public bool IsPlanned => Status == AppointmentStatus.Planned;
    public bool IsRequested => Status == AppointmentStatus.Requested;

    /// <summary>Düzenlenebilir ya da iptal edilebilir: planlanmış randevu ya da onay bekleyen talep.</summary>
    public bool IsOpen => IsPlanned || IsRequested;
    public string Time => $"{StartsAt:HH:mm} – {EndsAt:HH:mm}";
    public string Place => IsFieldVisit ? "Saha" : "Klinik";

    /// <summary>Yalnız olağan dışı aciliyet yazılır.</summary>
    public string Badge => Urgency switch
    {
        Urgency.Emergency => "ACİL",
        Urgency.Today => "BUGÜN",
        _ => ""
    };
}

/// <summary>Senkronizasyon protokolünün takvimde salt okunur görünen adımı.</summary>
public sealed record ProtocolTaskRow(Guid Id, DateOnly Date, string Protocol, string Animal, string Description, string Veterinarian, bool IsOverdue);

public sealed record WeekSchedule(DateOnly Monday, IReadOnlyList<AppointmentRow> Appointments, IReadOnlyList<ProtocolTaskRow> Tasks);

/// <param name="IsFree">Saat uygun mu.</param>
/// <param name="Message">Uygun değilse nedeni.</param>
/// <param name="Suggestions">En yakın boş başlangıç saatleri.</param>
public sealed record Availability(bool IsFree, string Message, IReadOnlyList<DateTime> Suggestions);

/// <summary>Hayvanın türünde uzman veteriner ve o günkü ilk boş saati.</summary>
public sealed record SuitableVeterinarian(Guid Id, string FullName, DateTime FirstFree);
