using Hrms.Domain.Common;
using Hrms.Domain.Enums;

namespace Hrms.Domain.Entities;

/// <summary>
/// A leave application and its approval workflow:
/// Pending → Approved | Rejected | Cancelled, and Approved → Cancelled (before the leave starts).
/// </summary>
public class LeaveRequest : AuditableEntity
{
    private LeaveRequest() { } // EF Core

    public LeaveRequest(Guid employeeId, Guid leaveTypeId, DateOnly startDate, DateOnly endDate, decimal totalDays, string reason)
    {
        if (endDate < startDate)
            throw new DomainException("End date cannot be before start date.");
        if (totalDays <= 0)
            throw new DomainException("A leave request must cover at least one working day.");

        EmployeeId = employeeId;
        LeaveTypeId = leaveTypeId;
        StartDate = startDate;
        EndDate = endDate;
        TotalDays = totalDays;
        Reason = reason.Trim();
        Status = LeaveStatus.Pending;
    }

    public Guid EmployeeId { get; private set; }
    public Employee? Employee { get; private set; }

    public Guid LeaveTypeId { get; private set; }
    public LeaveType? LeaveType { get; private set; }

    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal TotalDays { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public LeaveStatus Status { get; private set; }

    public Guid? ReviewedById { get; private set; }
    public Employee? ReviewedBy { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }
    public string? ReviewerComment { get; private set; }

    public bool Overlaps(DateOnly start, DateOnly end) => StartDate <= end && start <= EndDate;

    public void Approve(Guid reviewerId, DateTime nowUtc, string? comment = null)
    {
        EnsurePending("approved");
        EnsureNotSelfReview(reviewerId);

        Status = LeaveStatus.Approved;
        SetReview(reviewerId, nowUtc, comment);
    }

    public void Reject(Guid reviewerId, DateTime nowUtc, string comment)
    {
        EnsurePending("rejected");
        EnsureNotSelfReview(reviewerId);
        if (string.IsNullOrWhiteSpace(comment))
            throw new DomainException("A reason is required when rejecting a leave request.");

        Status = LeaveStatus.Rejected;
        SetReview(reviewerId, nowUtc, comment);
    }

    /// <returns>True when the request was previously approved, meaning the balance must be restored.</returns>
    public bool Cancel(DateOnly today)
    {
        if (Status is LeaveStatus.Rejected or LeaveStatus.Cancelled)
            throw new DomainException($"A {Status.ToString().ToLowerInvariant()} request cannot be cancelled.");
        if (Status == LeaveStatus.Approved && StartDate <= today)
            throw new DomainException("Approved leave that has already started cannot be cancelled.");

        var wasApproved = Status == LeaveStatus.Approved;
        Status = LeaveStatus.Cancelled;
        return wasApproved;
    }

    private void EnsurePending(string action)
    {
        if (Status != LeaveStatus.Pending)
            throw new DomainException($"Only pending requests can be {action}. Current status: {Status}.");
    }

    private void EnsureNotSelfReview(Guid reviewerId)
    {
        if (reviewerId == EmployeeId)
            throw new DomainException("You cannot review your own leave request.");
    }

    private void SetReview(Guid reviewerId, DateTime nowUtc, string? comment)
    {
        ReviewedById = reviewerId;
        ReviewedAtUtc = nowUtc;
        ReviewerComment = comment?.Trim();
    }
}
