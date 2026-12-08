using Hrms.Domain.Common;
using Hrms.Domain.Entities;
using Hrms.Domain.Enums;

namespace Hrms.UnitTests.Domain;

public class LeaveRequestTests
{
    private static readonly Guid Employee = Guid.NewGuid();
    private static readonly Guid Manager = Guid.NewGuid();
    private static readonly DateOnly Start = new(2026, 12, 14);

    private static LeaveRequest NewRequest() =>
        new(Employee, Guid.NewGuid(), Start, Start.AddDays(1), 2, "Personal work");

    [Fact]
    public void New_request_is_pending()
    {
        Assert.Equal(LeaveStatus.Pending, NewRequest().Status);
    }

    [Fact]
    public void Approve_sets_reviewer_and_status()
    {
        var leave = NewRequest();
        var now = DateTime.UtcNow;

        leave.Approve(Manager, now, "Enjoy");

        Assert.Equal(LeaveStatus.Approved, leave.Status);
        Assert.Equal(Manager, leave.ReviewedById);
        Assert.Equal(now, leave.ReviewedAtUtc);
        Assert.Equal("Enjoy", leave.ReviewerComment);
    }

    [Fact]
    public void Cannot_review_own_request()
    {
        var leave = NewRequest();
        Assert.Throws<DomainException>(() => leave.Approve(Employee, DateTime.UtcNow));
    }

    [Fact]
    public void Reject_requires_comment()
    {
        var leave = NewRequest();
        Assert.Throws<DomainException>(() => leave.Reject(Manager, DateTime.UtcNow, " "));
    }

    [Fact]
    public void Cannot_approve_twice()
    {
        var leave = NewRequest();
        leave.Approve(Manager, DateTime.UtcNow);
        Assert.Throws<DomainException>(() => leave.Approve(Manager, DateTime.UtcNow));
    }

    [Fact]
    public void Cancel_pending_returns_false_because_no_balance_was_used()
    {
        var leave = NewRequest();
        Assert.False(leave.Cancel(Start.AddDays(-5)));
        Assert.Equal(LeaveStatus.Cancelled, leave.Status);
    }

    [Fact]
    public void Cancel_approved_future_leave_returns_true_so_balance_is_restored()
    {
        var leave = NewRequest();
        leave.Approve(Manager, DateTime.UtcNow);
        Assert.True(leave.Cancel(Start.AddDays(-1)));
    }

    [Fact]
    public void Cannot_cancel_approved_leave_that_has_started()
    {
        var leave = NewRequest();
        leave.Approve(Manager, DateTime.UtcNow);
        Assert.Throws<DomainException>(() => leave.Cancel(Start));
    }

    [Fact]
    public void End_before_start_is_rejected() =>
        Assert.Throws<DomainException>(() => new LeaveRequest(Employee, Guid.NewGuid(), Start, Start.AddDays(-1), 1, "x"));
}

public class LeaveBalanceTests
{
    [Fact]
    public void Consume_and_restore_track_remaining()
    {
        var balance = new LeaveBalance(Guid.NewGuid(), Guid.NewGuid(), 2026, 12);

        balance.Consume(3);
        Assert.Equal(9, balance.Remaining);

        balance.Restore(1);
        Assert.Equal(10, balance.Remaining);
    }

    [Fact]
    public void Cannot_consume_more_than_remaining()
    {
        var balance = new LeaveBalance(Guid.NewGuid(), Guid.NewGuid(), 2026, 2);
        Assert.Throws<DomainException>(() => balance.Consume(3));
    }
}

public class EmployeeTests
{
    [Fact]
    public void Deactivate_sets_inactive_and_exit_date()
    {
        var e = new Employee("EMP0001", "A", "B", "a@b.com", new DateOnly(2024, 1, 1), Guid.NewGuid(), "Dev");
        e.Deactivate(new DateOnly(2026, 12, 31));

        Assert.Equal(EmploymentStatus.Inactive, e.Status);
        Assert.Equal(new DateOnly(2026, 12, 31), e.DateOfExit);
        Assert.False(e.IsActive);
    }

    [Fact]
    public void Exit_before_joining_is_rejected()
    {
        var e = new Employee("EMP0001", "A", "B", "a@b.com", new DateOnly(2024, 1, 1), Guid.NewGuid(), "Dev");
        Assert.Throws<DomainException>(() => e.Deactivate(new DateOnly(2023, 12, 31)));
    }

    [Fact]
    public void Email_is_normalised()
    {
        var e = new Employee("emp0001", "A", "B", "  A.B@Corp.COM ", new DateOnly(2024, 1, 1), Guid.NewGuid(), "Dev");
        Assert.Equal("a.b@corp.com", e.Email);
        Assert.Equal("EMP0001", e.EmployeeCode);
    }
}
