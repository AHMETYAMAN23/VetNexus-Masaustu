using VetNexus.Business.Preventive;
using VetNexus.Entities;

namespace VetNexus.Tests;

/// <summary>Takvim kuralları; veritabanı gerektirmez, tarihler sabittir.</summary>
public class ScheduleRuleTests
{
    private static DateOnly D(string date) => DateOnly.Parse(date);

    private static DateOnly? Next(PreventiveProcedure procedure, string today, string? last = null, string born = "2020-01-01", params ReproductionRecord[] events) =>
        ScheduleRule.For(procedure).NextDate(new ScheduleContext(
            new Cattle { BirthDate = D(born), Sex = Sex.Female }, last is null ? null : D(last), D(today), events));

    [Theory]
    [InlineData(null, "2026-06-10")]
    [InlineData("2026-06-01", "2026-11-28")]
    [InlineData("2025-06-01", "2025-11-28")]
    public void Periodic_counts_from_last_application(string? last, string expected) =>
        Assert.Equal(D(expected), Next(new PreventiveProcedure { Rule = RuleType.Periodic, IntervalDays = 180 }, "2026-06-10", last));

    [Theory]
    [InlineData("2026-04-01", null, null)] // 60 günlük, daha küçük
    [InlineData("2026-02-20", null, "2026-06-10")] // aralıkta
    [InlineData("2025-01-01", null, null)] // yaşı geçmiş
    [InlineData("2026-02-20", "2026-06-01", "2026-06-29")]
    public void Age_based_applies_only_inside_the_age_range(string born, string? last, string? expected) =>
        Assert.Equal(expected is null ? null : D(expected), Next(
            new PreventiveProcedure { Rule = RuleType.AgeBased, MinAgeDays = 90, MaxAgeDays = 180, DoseNo = 1, DaysBetweenDoses = 28 }, "2026-06-10", last, born));

    [Fact]
    public void Age_based_ends_after_last_dose_and_checks_sex()
    {
        var procedure = new PreventiveProcedure { Rule = RuleType.AgeBased, DoseNo = 3, DaysBetweenDoses = 0 };
        Assert.Null(Next(procedure, "2026-06-10", "2026-06-01"));
        procedure.SexCondition = Sex.Male;
        Assert.Null(Next(procedure, "2026-06-10"));
    }

    [Fact]
    public void Event_based_uses_latest_matching_event_and_never_becomes_overdue()
    {
        var procedure = new PreventiveProcedure { Rule = RuleType.EventBased, TriggerEvent = ReproductionEventType.Birth, DayOffset = 30 };
        ReproductionRecord Event(ReproductionEventType type, string date) => new() { Event = type, Date = D(date) };
        var events = new[] { Event(ReproductionEventType.Birth, "2025-05-20"), Event(ReproductionEventType.Birth, "2026-05-20"), Event(ReproductionEventType.Estrus, "2026-06-08") };
        Assert.Equal(D("2026-06-19"), Next(procedure, "2026-06-10", events: events));
        Assert.Null(Next(procedure, "2026-06-20", events: events));
        Assert.Null(Next(procedure, "2026-06-10"));
    }

    [Theory]
    [InlineData("2026-02-10", null, "2026-03-01")]
    [InlineData("2026-04-10", null, "2026-04-10")]
    [InlineData("2026-04-10", "2025-04-01", "2026-04-10")]
    [InlineData("2026-04-10", "2026-03-02", null)]
    [InlineData("2026-06-10", null, "2027-03-01")]
    public void Seasonal_runs_once_a_year(string today, string? last, string? expected) =>
        Assert.Equal(expected is null ? null : D(expected), Next(new PreventiveProcedure { Rule = RuleType.Seasonal, StartMonth = 3, EndMonth = 5 }, today, last));

    [Theory]
    [InlineData(4, 5, "2026-04-20", null, "2026-04-20")] // dönem sürüyor
    [InlineData(4, 5, "2026-04-20", "2026-04-05", "2027-04-01")] // bu dönem yapılmış
    [InlineData(4, 5, "2026-04-20", "2026-02-10", "2027-04-01")] // dönemden hemen önce yapılmış
    [InlineData(4, 5, "2026-04-20", "2025-04-05", "2026-04-20")]
    [InlineData(4, 5, "2026-07-01", null, "2027-04-01")] // kaçırıldı: gecikmiş değil, sonraki dönem
    [InlineData(11, 1, "2027-01-15", null, "2027-01-15")] // yıl sonunu aşan dönem
    [InlineData(11, 1, "2027-01-15", "2026-11-20", "2027-11-01")]
    [InlineData(11, 1, "2027-02-01", null, "2027-11-01")]
    public void Campaign_moves_to_next_period(int start, int end, string today, string? last, string expected) =>
        Assert.Equal(D(expected), Next(new PreventiveProcedure { Rule = RuleType.Campaign, StartMonth = start, EndMonth = end }, today, last));

    [Fact]
    public void Campaign_period_and_coverage()
    {
        var campaign = new CampaignRule(11, 1);
        Assert.Equal((D("2026-11-01"), D("2027-01-31")), campaign.LastStarted(D("2027-03-10")));
        Assert.Equal((D("2026-11-01"), D("2027-01-31")), campaign.LastStarted(D("2026-11-01")));
        Assert.True(campaign.Covers(D("2027-01-05"), D("2026-11-01")));
        Assert.False(campaign.Covers(D("2025-12-05"), D("2026-11-01")));
        Assert.False(campaign.Covers(null, D("2026-11-01")));
    }

    [Fact]
    public void Manual_has_no_date() => Assert.Null(Next(new PreventiveProcedure { Rule = RuleType.Manual }, "2026-06-10"));
}
