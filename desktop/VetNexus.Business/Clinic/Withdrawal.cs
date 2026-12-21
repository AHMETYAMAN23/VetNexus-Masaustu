namespace VetNexus.Business.Clinic;

/// <summary>
/// Süt, et ve yumurtanın arınma bitişleri. Bitiş günü ürün yeniden kullanılabilir; arınma yoksa tarih boştur.
/// </summary>
public sealed record Withdrawal(DateOnly? Milk, DateOnly? Meat, DateOnly? Egg)
{
    public static readonly Withdrawal None = new(null, null, null);

    /// <param name="lastDose">Son uygulama günü; süre bundan sayılır.</param>
    /// <param name="period">İlacın o türdeki süresi; yoksa arınma da yoktur.</param>
    /// <param name="hasMilk">Erkek hayvanda ve egzotiklerde süt arınması yazılmaz.</param>
    public static Withdrawal After(DateOnly lastDose, StockWithdrawalPeriod? period, bool hasMilk)
    {
        DateOnly? End(int days) => days > 0 ? lastDose.AddDays(days) : null;
        return period is null ? None : new Withdrawal(hasMilk ? End(period.MilkDays) : null, End(period.MeatDays), End(period.EggDays));
    }

    /// <summary>Aynı hayvanda birden çok ilaç varsa her ürün için en geç bitiş geçerlidir.</summary>
    public Withdrawal Merge(Withdrawal other) => new(Latest(Milk, other.Milk), Latest(Meat, other.Meat), Latest(Egg, other.Egg));

    public bool IsActive(DateOnly day) => Milk > day || Meat > day || Egg > day;

    /// <summary>Verilen günde bitmiş olanları düşürür.</summary>
    public Withdrawal ActiveOn(DateOnly day) => new(Milk > day ? Milk : null, Meat > day ? Meat : null, Egg > day ? Egg : null);

    public bool EndsOn(DateOnly day) => Milk == day || Meat == day || Egg == day;

    /// <summary>Örneğin "Arınmada: süt 3 gün, et 10 gün"; süren arınma yoksa boş.</summary>
    public string Describe(DateOnly today)
    {
        var parts = Products(today).Select(p => $"{p.Name} {p.End.DayNumber - today.DayNumber} gün").ToList();
        return parts.Count == 0 ? "" : "Arınmada: " + string.Join(", ", parts);
    }

    private IEnumerable<(string Name, DateOnly End)> Products(DateOnly today)
    {
        if (Milk > today) yield return ("süt", Milk.Value);
        if (Meat > today) yield return ("et", Meat.Value);
        if (Egg > today) yield return ("yumurta", Egg.Value);
    }

    private static DateOnly? Latest(DateOnly? a, DateOnly? b) => a is null || b > a ? b : a;
}

internal static class WithdrawalQueries
{
    public static Withdrawal Withdrawal(this Treatment t) => new(t.MilkWithdrawalEnd, t.MeatWithdrawalEnd, t.EggWithdrawalEnd);

    public static Withdrawal Merged(this IEnumerable<Treatment> treatments) =>
        treatments.Aggregate(Clinic.Withdrawal.None, (total, t) => total.Merge(t.Withdrawal()));

    /// <summary>Verilen günde ya da sonrasında biten arınması olan tedaviler.</summary>
    public static IQueryable<Treatment> WithWithdrawalFrom(this IQueryable<Treatment> treatments, DateOnly day) =>
        treatments.Where(t => t.MilkWithdrawalEnd >= day || t.MeatWithdrawalEnd >= day || t.EggWithdrawalEnd >= day);

    /// <summary>Bugün arınmada olan hayvanların süren arınmaları.</summary>
    public static Dictionary<Guid, Withdrawal> ActiveWithdrawals(this IUnitOfWork uow, DateOnly today) =>
        uow.Query<Treatment>().AsNoTracking().WithWithdrawalFrom(today).ToList().GroupBy(t => t.AnimalId)
            .Select(g => (Animal: g.Key, Withdrawal: g.Merged().ActiveOn(today))).Where(x => x.Withdrawal.IsActive(today))
            .ToDictionary(x => x.Animal, x => x.Withdrawal);
}
