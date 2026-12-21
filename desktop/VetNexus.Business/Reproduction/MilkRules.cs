namespace VetNexus.Business.Reproduction;

public readonly record struct DailyMilk(DateOnly Date, decimal Litres);

/// <summary>Son 7 gün ortalamasının önceki 7 güne göre değişimi. Oran artıysa verim düşmüştür.</summary>
public sealed record MilkDrop(decimal LastAverage, decimal PreviousAverage, decimal Rate)
{
    public bool IsAlert => Rate > MilkRules.AlertRate;
}

/// <summary>Günlük toplam ve verim düşüşü hesabı; risk hesabı da aynı kuralı kullanır.</summary>
public static class MilkRules
{
    /// <summary>Bu orandan fazla düşüş mastitis ya da hastalık şüphesi sayılır.</summary>
    public const decimal AlertRate = 0.20m;

    /// <summary>Karşılaştırma için her 7 günde en az bu kadar ölçüm günü gerekir.</summary>
    public const int MinDays = 3;

    /// <summary>Standart laktasyon süresi (gün).</summary>
    public const int LactationDays = 305;

    public static List<DailyMilk> Daily(IEnumerable<MilkMeasurement> measurements) =>
        measurements.GroupBy(m => m.Date).Select(g => new DailyMilk(g.Key, g.Sum(m => m.Litres))).OrderBy(d => d.Date).ToList();

    /// <summary>Ölçüm yetersizse boş döner; eksik veri düşüş sayılmaz.</summary>
    public static MilkDrop? Drop(IEnumerable<DailyMilk> days, DateOnly today)
    {
        var list = days.ToList();
        var last = list.Where(d => d.Date > today.AddDays(-7) && d.Date <= today).ToList();
        var previous = list.Where(d => d.Date > today.AddDays(-14) && d.Date <= today.AddDays(-7)).ToList();
        if (last.Count < MinDays || previous.Count < MinDays) return null;
        var (now, before) = (last.Average(d => d.Litres), previous.Average(d => d.Litres));
        return before <= 0 ? null : new MilkDrop(Math.Round(now, 1), Math.Round(before, 1), (before - now) / before);
    }

    /// <summary>Son 14 günün ölçümlerinden hayvan başına değişim.</summary>
    internal static Dictionary<Guid, MilkDrop> Drops(IUnitOfWork uow, DateOnly today)
    {
        var from = today.AddDays(-13);
        return uow.Query<MilkMeasurement>().AsNoTracking().Where(m => m.Date >= from && m.Date <= today).ToList().GroupBy(m => m.AnimalId)
            .Select(g => (g.Key, Drop: Drop(Daily(g), today))).Where(d => d.Drop is not null).ToDictionary(d => d.Key, d => d.Drop!);
    }
}
