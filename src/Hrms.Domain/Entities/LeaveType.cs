using Hrms.Domain.Common;

namespace Hrms.Domain.Entities;

public class LeaveType : AuditableEntity
{
    private LeaveType() { } // EF Core

    public LeaveType(string code, string name, decimal annualAllocation, bool isPaid = true, int? maxConsecutiveDays = null)
    {
        if (annualAllocation < 0)
            throw new DomainException("Annual allocation cannot be negative.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        AnnualAllocation = annualAllocation;
        IsPaid = isPaid;
        MaxConsecutiveDays = maxConsecutiveDays;
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal AnnualAllocation { get; private set; }
    public bool IsPaid { get; private set; }

    /// <summary>Upper limit of working days for a single request; null means unlimited.</summary>
    public int? MaxConsecutiveDays { get; private set; }
}
