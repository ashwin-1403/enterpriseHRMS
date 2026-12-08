using Hrms.Domain.Services;

namespace Hrms.UnitTests.Domain;

public class WorkingDayCalculatorTests
{
    [Fact]
    public void Excludes_weekends()
    {
        // Mon 7 Dec 2026 → Sun 13 Dec 2026
        var days = WorkingDayCalculator.CountWorkingDays(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13));
        Assert.Equal(5, days);
    }

    [Fact]
    public void Excludes_holidays()
    {
        var holidays = new HashSet<DateOnly> { new(2026, 12, 25) }; // Friday
        var days = WorkingDayCalculator.CountWorkingDays(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 25), holidays);
        Assert.Equal(4, days);
    }

    [Fact]
    public void Weekend_only_range_is_zero()
    {
        var days = WorkingDayCalculator.CountWorkingDays(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 13));
        Assert.Equal(0, days);
    }

    [Fact]
    public void Reversed_range_is_zero() =>
        Assert.Equal(0, WorkingDayCalculator.CountWorkingDays(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 9)));
}

public class LeavePolicyTests
{
    [Theory]
    [InlineData(2020, 5, 2026, 12)]   // joined in an earlier year → full allocation
    [InlineData(2026, 1, 2026, 12)]   // January joiner → full
    [InlineData(2026, 7, 2026, 6)]    // July → 6 of 12 months
    [InlineData(2026, 12, 2026, 1)]   // December → 1 month
    [InlineData(2027, 1, 2026, 0)]    // joins next year → nothing this year
    public void Pro_rates_by_joining_month(int joinYear, int joinMonth, int year, decimal expected) =>
        Assert.Equal(expected, LeavePolicy.ProRate(12, new DateOnly(joinYear, joinMonth, 15), year));

    [Fact]
    public void Rounds_down_to_half_day() =>
        // 10 days * 5/12 = 4.1666 → 4.0
        Assert.Equal(4.0m, LeavePolicy.ProRate(10, new DateOnly(2026, 8, 1), 2026));
}
