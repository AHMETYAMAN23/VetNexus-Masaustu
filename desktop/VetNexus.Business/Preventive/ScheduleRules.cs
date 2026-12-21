namespace VetNexus.Business.Preventive;

/// <summary>Bir hayvanın takvim hesabında kullanılan bilgileri.</summary>
/// <param name="Animal">Hayvan ya da kanatlı partisi.</param>
/// <param name="Last">İşlemin en son uygulandığı gün; hiç uygulanmadıysa boş.</param>
/// <param name="Today">Hesabın yapıldığı gün.</param>
/// <param name="Events">Hayvanın üreme kayıtları.</param>
internal sealed record ScheduleContext(RegisteredAnimal Animal, DateOnly? Last, DateOnly Today, IReadOnlyList<ReproductionRecord> Events);

/// <summary>
/// Koruyucu işlemin sıradaki tarihini bulan kural. Her kural türü kendi hesabını yapar; takvim hangisiyle çalıştığını bilmez.
/// </summary>
internal abstract class ScheduleRule
{
    /// <summary>Sıradaki tarih; bugünden önceyse gecikmiştir. İşlem beklenmiyorsa null.</summary>
    public abstract DateOnly? NextDate(ScheduleContext context);

    /// <summary>İşlemin açık döneminin başı; gecikme bundan önceye sayılmaz.</summary>
    public virtual DateOnly PeriodStart(DateOnly today) => DateOnly.MinValue;

    public static ScheduleRule For(PreventiveProcedure p) => p.Rule switch
    {
        RuleType.Periodic => new PeriodicRule(p.IntervalDays ?? 365),
        RuleType.AgeBased => new AgeBasedRule(p.MinAgeDays ?? 0, p.MaxAgeDays ?? int.MaxValue, p.SexCondition, p.DoseNo, p.DaysBetweenDoses ?? 0),
        RuleType.EventBased => new EventBasedRule(p.TriggerEvent, p.DayOffset ?? 0),
        RuleType.Seasonal => new SeasonalRule(p.StartMonth ?? 1, p.EndMonth ?? 12),
        RuleType.Campaign => new CampaignRule(p.StartMonth ?? 1, p.EndMonth ?? 12),
        _ => new ManualRule()
    };
}

/// <summary>Son uygulamadan sonra sabit aralıkla.</summary>
internal sealed class PeriodicRule(int intervalDays) : ScheduleRule
{
    public override DateOnly? NextDate(ScheduleContext c) => c.Last?.AddDays(intervalDays) ?? c.Today;
}

/// <summary>Belirli yaş aralığında; aşı serisinde doz aralığıyla. Yalnız tek tek izlenen hayvanlarda.</summary>
internal sealed class AgeBasedRule(int minAgeDays, int maxAgeDays, Sex? sex, int? doseNo, int daysBetweenDoses) : ScheduleRule
{
    public override DateOnly? NextDate(ScheduleContext c)
    {
        if (c.Animal is not Animal animal || (sex is not null && sex != animal.Sex)) return null;
        var age = animal.AgeInDays(c.Today);
        if (age < minAgeDays || age > maxAgeDays) return null;
        if (c.Last is null) return c.Today;
        return doseNo is not null && daysBetweenDoses > 0 ? c.Last.Value.AddDays(daysBetweenDoses) : null;
    }
}

/// <summary>Doğum ya da tohumlama gibi bir olaydan belirli gün sonra; günü geçince listeden düşer.</summary>
internal sealed class EventBasedRule(ReproductionEventType? trigger, int dayOffset) : ScheduleRule
{
    public override DateOnly? NextDate(ScheduleContext c)
    {
        var record = c.Events.Where(e => trigger is null || e.Event == trigger).MaxBy(e => e.Date);
        return record?.Date.AddDays(dayOffset) is { } target && target >= c.Today ? target : null;
    }
}

/// <summary>Yılda bir, mevsim ayları içinde.</summary>
internal sealed class SeasonalRule(int startMonth, int endMonth) : ScheduleRule
{
    public override DateOnly? NextDate(ScheduleContext c)
    {
        if (c.Today.Month >= startMonth && c.Today.Month <= endMonth) return c.Last?.Year == c.Today.Year ? null : c.Today;
        return new DateOnly(c.Today.Month > endMonth ? c.Today.Year + 1 : c.Today.Year, startMonth, 1);
    }

    public override DateOnly PeriodStart(DateOnly today) => new(today.Year, startMonth, 1);
}

/// <summary>
/// Yıllık kampanya dönemi. Kaçırılan kampanya gecikmiş sayılmaz; vade bir sonraki dönemdir. Dönem yıl sonunu aşabilir.
/// </summary>
internal sealed class CampaignRule(int startMonth, int endMonth) : ScheduleRule
{
    /// <summary>Dönemden kısa süre önce yapılan uygulama o dönem için geçerlidir.</summary>
    private const int MinIntervalDays = 120;

    public override DateOnly? NextDate(ScheduleContext c)
    {
        var (start, _) = OpenOrNext(c.Today);
        if (c.Last is { } last)
        {
            var next = OnOrAfter(last.AddDays(MinIntervalDays));
            if (next > start) return next;
        }

        return start > c.Today ? start : c.Today;
    }

    public override DateOnly PeriodStart(DateOnly today) => OpenOrNext(today).Start;

    /// <summary>Uygulama, <paramref name="periodStart"/> günü başlayan dönemi karşılıyor mu?</summary>
    public bool Covers(DateOnly? last, DateOnly periodStart) => last is { } date && OnOrAfter(date.AddDays(MinIntervalDays)) > periodStart;

    /// <summary>Verilen günde süren, yoksa en son başlamış dönem.</summary>
    public (DateOnly Start, DateOnly End) LastStarted(DateOnly date)
    {
        var thisYear = Period(date.Year);
        return thisYear.Start <= date ? thisYear : Period(date.Year - 1);
    }

    private (DateOnly Start, DateOnly End) Period(int year)
    {
        var start = new DateOnly(year, startMonth, 1);
        var months = (endMonth - startMonth + 12) % 12 + 1;
        return (start, start.AddMonths(months).AddDays(-1));
    }

    private (DateOnly Start, DateOnly End) OpenOrNext(DateOnly date) =>
        Enumerable.Range(date.Year - 1, 3).Select(Period).First(p => p.End >= date);

    private DateOnly OnOrAfter(DateOnly date)
    {
        var start = Period(date.Year).Start;
        return start >= date ? start : Period(date.Year + 1).Start;
    }
}

/// <summary>Takvimi olmayan, yalnız gerektiğinde uygulanan işlem.</summary>
internal sealed class ManualRule : ScheduleRule
{
    public override DateOnly? NextDate(ScheduleContext context) => null;
}
