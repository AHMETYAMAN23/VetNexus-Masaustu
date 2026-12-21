using VetNexus.Business.Clinic;
using VetNexus.Entities;

namespace VetNexus.Tests;

public class WithdrawalTests
{
    private static readonly DateOnly Day = new(2027, 1, 10);

    [Fact]
    public void Ends_are_counted_from_the_last_dose()
    {
        var period = new StockWithdrawalPeriod { Kind = AnimalKind.Cattle, MilkDays = 7, MeatDays = 28 };
        Assert.Equal(new Withdrawal(new(2027, 1, 17), new(2027, 2, 7), null), Withdrawal.After(Day, period, hasMilk: true));
        Assert.Null(Withdrawal.After(Day, period, hasMilk: false).Milk);
        Assert.Equal(Withdrawal.None, Withdrawal.After(Day, null, hasMilk: true));
    }

    [Fact]
    public void Latest_end_wins_and_the_end_day_is_free()
    {
        var merged = new Withdrawal(Day.AddDays(3), Day.AddDays(5), null).Merge(new Withdrawal(Day.AddDays(1), Day.AddDays(9), Day));
        Assert.Equal(new Withdrawal(Day.AddDays(3), Day.AddDays(9), Day), merged);
        Assert.Equal("Arınmada: süt 3 gün, et 9 gün", merged.Describe(Day));
        Assert.True(merged.EndsOn(Day));
        Assert.Null(merged.ActiveOn(Day).Egg);
        Assert.False(merged.IsActive(Day.AddDays(9)));
        Assert.Equal("", merged.Describe(Day.AddDays(9)));
    }

    [Fact]
    public void Next_feast_uses_the_list_then_estimates_by_the_hijri_year()
    {
        DateOnly[] days = [new(2026, 5, 27), new(2027, 5, 16)];
        Assert.Equal(new FeastDay(new(2027, 5, 16), 126, false), WithdrawalService.NextFeast(Day, days));
        Assert.Equal(0, WithdrawalService.NextFeast(new(2027, 5, 16), days).DaysLeft);
        Assert.Equal((new DateOnly(2027, 5, 16).AddDays(354), true), (WithdrawalService.NextFeast(new(2027, 5, 17), days).Day, WithdrawalService.NextFeast(new(2027, 5, 17), days).IsEstimate));
        Assert.Equal(new DateOnly(2027, 5, 16), WithdrawalService.NextFeast(Day, []).Day);
    }
}
