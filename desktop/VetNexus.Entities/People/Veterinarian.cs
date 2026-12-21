namespace VetNexus.Entities;

/// <summary>Klinikte ya da sahada çalışan veteriner hekim.</summary>
public class Veterinarian : BaseEntity, ISoftDelete
{
    public const int DefaultDailyMinutes = 480;

    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string DiplomaNo { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public AnimalGroup Specialties { get; set; }
    public string CalendarColor { get; set; } = "#1F3D2E";
    public bool WorksInField { get; set; } = true;
    public int DailyWorkMinutes { get; set; } = DefaultDailyMinutes;

    public List<VeterinarianWorkingHour> WorkingHours { get; set; } = [];
    public List<VeterinarianLeave> Leaves { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}

/// <summary>Veterinerin bir haftanın gününde çalıştığı saat aralığı.</summary>
public class VeterinarianWorkingHour : BaseEntity
{
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DayOfWeek Day { get; set; }
    public TimeOnly StartsAt { get; set; }
    public TimeOnly EndsAt { get; set; }
}

/// <summary>Veterinerin izinli olduğu zaman aralığı.</summary>
public class VeterinarianLeave : BaseEntity
{
    public Guid VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Reason { get; set; } = "";
}
