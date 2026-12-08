namespace Hrms.Domain.Services;

/// <summary>Counts chargeable leave days in a date range, excluding weekends and public holidays.</summary>
public static class WorkingDayCalculator
{
    public static int CountWorkingDays(DateOnly start, DateOnly end, IReadOnlySet<DateOnly>? holidays = null)
    {
        if (end < start)
            return 0;

        var count = 0;
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;
            if (holidays is not null && holidays.Contains(day))
                continue;
            count++;
        }
        return count;
    }
}
