using System.ComponentModel;

namespace VetNexus.Business.Field;

public enum RiskLevel
{
    [Description("Veri yok")] NoData,
    [Description("Sağlıklı")] Healthy,
    [Description("Düşük")] Low,
    [Description("Orta")] Medium,
    [Description("Yüksek")] High,
    [Description("Çok yüksek")] VeryHigh
}

/// <param name="Rate">Ölen sayısının başlangıç sayısına oranı.</param>
public sealed record DeathEvent(DateOnly Date, double Rate, Guid FlockId);

/// <summary>Ölçümü olan inek sayısı, verimi düşenler ve düşüşlerin ortalama şiddeti (0–1).</summary>
public sealed record MilkDropSummary(int Measured, int Dropped, double Severity);

public sealed record FarmRiskInput(Guid Id, string Name, string District, string Village)
{
    public GeoPoint? Location { get; init; }
    public bool HasPoultry { get; init; }
    public bool HasRuminants { get; init; }

    /// <summary>Hayvanların laboratuvar ve kanatlı kurallarından gelen ortalama hastalık işareti (0–1).</summary>
    public double HealthSignal { get; init; }

    /// <summary>Gecikmiş koruyucu işlemi olmayanların oranı.</summary>
    public double? Coverage { get; init; }
    public double? DelayRate { get; init; }
    public IReadOnlyList<(DateOnly Date, Symptoms Symptoms)> Visits { get; init; } = [];
    public IReadOnlyList<DeathEvent> Deaths { get; init; } = [];
    public DateOnly? LastRecordOn { get; init; }
    public MilkDropSummary? Milk { get; init; }
}

/// <param name="Suspicion">Bildirimi gerekebilecek hastalık şüphesi.</param>
/// <param name="ClusterStart">Şap şüphesi varsa ilk belirtili kayıt günü.</param>
public sealed record FarmRisk(FarmRiskInput Farm, RiskLevel Level, double Score, IReadOnlyList<string> Reasons, string? Suspicion, DateOnly? ClusterStart);

/// <summary>
/// İşletme risk puanı. Bileşenler ağırlıklarıyla 1 − Π(1 − ağırlık × bileşen) olarak birleşir; olaylar 14 günde yarıya iner,
/// yakın işletmelerin riski uzaklıkla azalarak eklenir.
/// </summary>
public static class RiskRules
{
    public const int WindowDays = 30, NoDataDays = 90;
    public const string FootAndMouthWarning = "Şap şüphesi: İl/İlçe Tarım Müdürlüğüne bildirim gerekebilir.";
    public const string PoultryWarning = "Kuş gribi / Newcastle şüphesi: İl/İlçe Tarım Müdürlüğüne bildirim gerekebilir.";
    private const double HealthWeight = 0.6, SymptomWeight = 0.9, PreventiveWeight = 0.5, DeathWeight = 0.9, NeighbourWeight = 0.6, MilkWeight = 0.5;
    private const double HalfLifeDays = 14, NeighbourScaleKm = 5, NeighbourMaxKm = 20, NeighbourReasonLimit = 0.05;

    /// <summary>Beklenen kanatlı ölümü %2; bunun %5 üstü bileşeni doyurur. Son 7 günde %2 ölüm artış sayılır.</summary>
    private const double NormalDeathRate = 0.02, DeathSaturation = 0.05, DeathAlertRate = 0.02;

    /// <summary>Süt veriminde %50 düşüş en yüksek şiddettir.</summary>
    private const double MilkDropSaturation = 0.50;
    private const double BroilerDeathLimit = 0.05, LayerDeathLimit = 0.08, OverdueVaccineSignal = 0.60;

    public static RiskLevel Classify(double score) => score switch
    {
        >= 0.70 => RiskLevel.VeryHigh, >= 0.45 => RiskLevel.High, >= 0.25 => RiskLevel.Medium, >= 0.10 => RiskLevel.Low, _ => RiskLevel.Healthy
    };

    public static double MilkSeverity(double dropRate) => Math.Min(1, dropRate / MilkDropSaturation);

    /// <summary>Kanatlı partisi: ölüm oranı sınıra eşitken 0,5; yaşı geçmiş zorunlu aşı varsa en az 0,6.</summary>
    public static double FlockSignal(PoultryFlock flock, bool hasOverdueVaccine)
    {
        var limit = flock.Purpose == PoultryPurpose.Meat ? BroilerDeathLimit : LayerDeathLimit;
        var signal = (double)flock.MortalityPercent / 100 / limit * 0.5;
        return Math.Clamp(hasOverdueVaccine ? Math.Max(signal, OverdueVaccineSignal) : signal, 0, 0.99);
    }

    public static List<FarmRisk> Calculate(IReadOnlyList<FarmRiskInput> farms, DateOnly from, DateOnly to)
    {
        var own = farms.Select(f => OwnRisk(f, from, to)).ToList();
        return own.Select(r => r.Level == RiskLevel.NoData ? r : WithNeighbours(r, own)).ToList();
    }

    private static FarmRisk OwnRisk(FarmRiskInput f, DateOnly from, DateOnly to)
    {
        double Decay(DateOnly day) => Math.Pow(0.5, Math.Max(0, to.DayNumber - day.DayNumber) / HalfLifeDays);
        var visits = f.Visits.Where(v => v.Symptoms != Symptoms.None && v.Date >= from && v.Date <= to).ToList();
        var flocks = f.Deaths.Where(d => d.Date >= from && d.Date <= to).GroupBy(d => d.FlockId).ToList();
        var symptom = 1 - Math.Exp(-visits.Sum(v => v.Symptoms.Severity() * Decay(v.Date)));
        var preventive = 0.5 * (1 - (f.Coverage ?? 1)) + 0.5 * (f.DelayRate ?? 0);
        var death = flocks.Select(g => Math.Clamp((g.Sum(d => d.Rate * Decay(d.Date)) - NormalDeathRate) / DeathSaturation, 0, 1)).DefaultIfEmpty().Max();
        var weekDeaths = flocks.Select(g => g.Where(d => d.Date > to.AddDays(-7)).Sum(d => d.Rate)).DefaultIfEmpty().Max();
        var milk = f.Milk is { Measured: > 0 } m ? (double)m.Dropped / m.Measured * m.Severity : 0;

        var all = visits.Aggregate(Symptoms.None, (sum, v) => sum | v.Symptoms);
        var footAndMouth = f.HasRuminants && all.HasFlag(SymptomReader.FootAndMouth);
        var suspicion = footAndMouth ? FootAndMouthWarning : f.HasPoultry && weekDeaths >= DeathAlertRate ? PoultryWarning : null;
        var reasons = new List<string>();
        if (visits.Count > 0) reasons.Add($"Son {to.DayNumber - visits.Min(v => v.Date).DayNumber + 1} günde {all.Describe()} ({visits.Count} kayıt)");
        if (f.Coverage < 0.9) reasons.Add($"Koruyucu işlem kapsamı %{f.Coverage * 100:0}");
        if (f.DelayRate > 0.2) reasons.Add($"Gecikmiş koruyucu işlem oranı %{f.DelayRate * 100:0}");
        if (f.HasPoultry && weekDeaths > 0) reasons.Add($"Kanatlı partisinde son 7 günde ölüm %{((decimal)weekDeaths * 100).ToAmount()}");
        if (f.Milk is { Dropped: > 0 } drop) reasons.Add($"Süt verimi {drop.Dropped}/{drop.Measured} inekte düştü (mastitis şüphesi)");
        if (f.HealthSignal >= 0.2) reasons.Add("Laboratuvar sonuçları ya da kanatlı ölümleri hastalık işareti veriyor");

        var hasData = f.LastRecordOn >= to.AddDays(-NoDataDays);
        var score = hasData ? Combine(HealthWeight * f.HealthSignal, SymptomWeight * symptom, PreventiveWeight * preventive, DeathWeight * death, MilkWeight * milk) : 0;
        return new FarmRisk(f, hasData ? Classify(score) : RiskLevel.NoData, score, hasData ? reasons : [$"Son {NoDataDays} günde kayıt yok"], hasData ? suspicion : null,
            footAndMouth ? visits.Min(v => v.Date) : null);
    }

    private static FarmRisk WithNeighbours(FarmRisk risk, List<FarmRisk> all)
    {
        if (risk.Farm.Location is not { } location) return risk;
        var effects = all.Where(o => o.Farm.Id != risk.Farm.Id && o.Score > 0 && o.Farm.Location is not null).Select(o => (Other: o, Km: location.DistanceKm(o.Farm.Location!.Value)))
            .Where(o => o.Km <= NeighbourMaxKm).Select(o => (o.Other, o.Km, Effect: NeighbourWeight * o.Other.Score * Math.Exp(-o.Km / NeighbourScaleKm))).ToList();
        if (effects.Count == 0) return risk;
        var score = Combine([risk.Score, .. effects.Select(e => e.Effect)]);
        var strongest = effects.MaxBy(e => e.Effect);
        var reasons = strongest.Effect < NeighbourReasonLimit ? risk.Reasons
            : [.. risk.Reasons, $"{strongest.Km:0} km uzaktaki işletmede {(strongest.Other.ClusterStart is null ? "yüksek risk" : "şap şüphesi")}"];
        return risk with { Score = score, Level = Classify(score), Reasons = reasons };
    }

    private static double Combine(params double[] parts) => 1 - parts.Aggregate(1.0, (left, p) => left * (1 - Math.Clamp(p, 0, 1)));
}
