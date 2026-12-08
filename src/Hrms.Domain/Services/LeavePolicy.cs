namespace Hrms.Domain.Services;

public static class LeavePolicy
{
    /// <summary>
    /// Pro-rates an annual entitlement for an employee joining mid-year, counting the
    /// joining month as a full month and rounding down to the nearest half day.
    /// </summary>
    public static decimal ProRate(decimal annualAllocation, DateOnly dateOfJoining, int year)
    {
        if (dateOfJoining.Year < year)
            return annualAllocation;
        if (dateOfJoining.Year > year)
            return 0;

        var monthsRemaining = 12 - dateOfJoining.Month + 1;
        var raw = annualAllocation * monthsRemaining / 12m;
        return Math.Floor(raw * 2) / 2;
    }
}
