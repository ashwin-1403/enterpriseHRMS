using Hrms.Domain.Common;

namespace Hrms.Domain.Entities;

/// <summary>Per-employee, per-leave-type, per-year entitlement ledger.</summary>
public class LeaveBalance : AuditableEntity
{
    private LeaveBalance() { } // EF Core

    public LeaveBalance(Guid employeeId, Guid leaveTypeId, int year, decimal allocated)
    {
        if (allocated < 0)
            throw new DomainException("Allocated days cannot be negative.");

        EmployeeId = employeeId;
        LeaveTypeId = leaveTypeId;
        Year = year;
        Allocated = allocated;
    }

    public Guid EmployeeId { get; private set; }
    public Employee? Employee { get; private set; }

    public Guid LeaveTypeId { get; private set; }
    public LeaveType? LeaveType { get; private set; }

    public int Year { get; private set; }
    public decimal Allocated { get; private set; }
    public decimal Used { get; private set; }

    public decimal Remaining => Allocated - Used;

    public bool CanConsume(decimal days) => days > 0 && days <= Remaining;

    public void Consume(decimal days)
    {
        if (days <= 0)
            throw new DomainException("Days to consume must be positive.");
        if (days > Remaining)
            throw new DomainException($"Insufficient leave balance. Remaining: {Remaining}, requested: {days}.");

        Used += days;
    }

    public void Restore(decimal days)
    {
        if (days <= 0)
            throw new DomainException("Days to restore must be positive.");
        if (days > Used)
            throw new DomainException("Cannot restore more days than were used.");

        Used -= days;
    }
}
