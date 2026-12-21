namespace VetNexus.Business.Field;

/// <summary>Saha görevinin kaynağı; görev kaydında da bu adla durur.</summary>
public static class FieldSources
{
    public const string Preventive = "Preventive", Pregnancy = "Pregnancy", Protocol = "Protocol", Collection = "Collection", Checkup = "Checkup", Surveillance = "Surveillance";
}

/// <summary>Bekleyen tek bir iş. Anahtar aynı işin iki plana girmesini önler.</summary>
public sealed record FieldWork(
    string Source, Guid SourceId, Guid FarmId, Guid? AnimalId, string? Animal, AnimalGroup? Group, FieldTaskType Type, string Label, DateOnly? DueOn, int DaysLate, int Minutes,
    bool NeverApplied = false)
{
    public string Key => KeyOf(Source, SourceId, AnimalId);
    public string Status => NeverApplied && DaysLate > 0 ? "Hiç uygulanmamış" : DaysLate > 0 ? $"{DaysLate} gün gecikti" : DueOn is { } due ? due.ToText() : "";

    public static string KeyOf(string source, Guid sourceId, Guid? animalId) => $"{source}:{sourceId:N}:{animalId:N}";
}

public sealed record PoolFarm(
    Guid Id, string Name, string Place, string Animals, string Work, int Minutes, RiskLevel Risk, BiosecurityClass Biosecurity, int Priority, int DaysLate, int Upcoming,
    string RiskReasons, IReadOnlyList<FieldWork> Tasks);

/// <param name="Obstacle">Plan kaydedilemeyecekse nedeni (ör. izin).</param>
public sealed record FieldPool(int CapacityMinutes, IReadOnlyList<PoolFarm> Farms, string? Obstacle);

public sealed record FieldRequest(Guid? VeterinarianId, DateOnly Date, IReadOnlyCollection<string> Keys)
{
    /// <summary>Şüpheli işletmeler günün sonuna değil ayrı tura alınır.</summary>
    public bool SeparateTour { get; init; }

    /// <summary>Elle verilen işletme sırası.</summary>
    public IReadOnlyList<Guid>? Order { get; init; }

    /// <summary>Gün uzak bir işletmeye ayrıldı; yol sınırı uyarısı verilmez.</summary>
    public bool IsDedicated { get; init; }
}

public sealed record FieldStop(
    int TourNo, int Order, Guid FarmId, string Farm, string Place, BiosecurityClass Biosecurity, int TaskCount, string Work, int WorkMinutes, double Km, int TravelMinutes,
    TimeOnly Arrival, int AnimalsLeft)
{
    public string LeftText => AnimalsLeft == 0 ? "" : $"{AnimalsLeft} hayvan kaldı";
    public string WorkTime => WorkMinutes.ToDuration();
}

public sealed record FieldTour(IReadOnlyList<FieldStop> Stops, double TotalKm, int TravelMinutes, int WorkMinutes, int CapacityMinutes, TimeOnly ReturnAt, IReadOnlyList<string> Warnings)
{
    public int TotalMinutes => TravelMinutes + WorkMinutes;
    public string Summary => $"{Stops.Count} işletme, {Stops.Sum(s => s.TaskCount)} iş, {TotalKm.ToString("0.0", Formatting.Turkish)} km. Yol {TravelMinutes.ToDuration()} + iş {WorkMinutes.ToDuration()}"
        + $" = {TotalMinutes.ToDuration()} (günlük süre {CapacityMinutes.ToDuration()}). Dönüş {ReturnAt:HH\\:mm}.";
}

public sealed record FieldRoute(FieldTour Main, FieldTour? Separate)
{
    public IReadOnlyList<FieldStop> Stops => [.. Main.Stops, .. Separate?.Stops ?? []];
}

/// <param name="Explanation">Seçimin gerekçesi ve dışarıda kalanlar.</param>
/// <param name="FarFarms">Önceliği yüksek ama yol sınırına sığmayan işletmeler.</param>
public sealed record FieldSuggestion(IReadOnlyList<string> Keys, FieldRoute Route, string Explanation, IReadOnlyList<LookupItem> FarFarms, bool IsDedicated);

public sealed record FieldPlanRow(Guid Id, DateOnly Date, Guid VeterinarianId, string Veterinarian, int Farms, int Tasks, int Done, decimal Km, int Minutes)
{
    public string Progress => $"{Done}/{Tasks}";
    public string Duration => Minutes.ToDuration();
}

public sealed record FieldTaskRow(Guid Id, int TourNo, int Order, string Farm, string Place, string Task, BiosecurityClass Biosecurity, FieldTaskStatus Status);

public static class FieldText
{
    public const string BiosecurityChecklist =
        "Şüpheli ziyaretten önce: tek kullanımlık tulum ve galoş giyin; girişte ve çıkışta el, çizme ve ekipmanı, çıkışta araç tekerleklerini dezenfekte edin.";

    public static string ToDuration(this int minutes) => minutes < 60 ? $"{minutes} dk" : minutes % 60 == 0 ? $"{minutes / 60} sa" : $"{minutes / 60} sa {minutes % 60} dk";
}
