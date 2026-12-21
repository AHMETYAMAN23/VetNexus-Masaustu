namespace VetNexus.Business.People;

/// <summary>Veteriner listesinin satırı.</summary>
public sealed record VeterinarianRow(
    Guid Id, string FullName, string DiplomaNo, string Phone, string? Email, AnimalGroup Specialties, string CalendarColor,
    bool WorksInField, int DailyWorkMinutes, bool IsActive)
{
    public decimal DailyWorkHours => DailyWorkMinutes / 60m;
    public string Status => IsActive ? "Aktif" : "Pasif";
}

/// <summary>Ekleme ve düzenleme bilgileri. <see cref="Id"/> boşsa yeni kayıttır.</summary>
public sealed record VeterinarianForm
{
    public Guid? Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string DiplomaNo { get; init; } = "";
    public string Phone { get; init; } = "";
    public string? Email { get; init; }
    public AnimalGroup Specialties { get; init; }
    public string CalendarColor { get; init; } = "#1F3D2E";
    public bool WorksInField { get; init; } = true;

    /// <summary>Kaydın düzenlemeye açıldığı andaki damgası.</summary>
    public byte[]? RowVersion { get; init; }
}

public sealed record WorkingHours(DayOfWeek Day, TimeOnly StartsAt, TimeOnly EndsAt);

/// <param name="DailyWorkMinutes">Saha planının günlük kapasitesi.</param>
/// <param name="Days">Çalışılan günler; listede olmayan gün tatildir.</param>
public sealed record WorkSchedule(int DailyWorkMinutes, IReadOnlyList<WorkingHours> Days);

public sealed record LeaveRow(Guid Id, DateTime StartsAt, DateTime EndsAt, string Reason);
