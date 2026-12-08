using Hrms.Application.Common.Exceptions;
using Hrms.Application.Features.Leave.Commands;
using Hrms.Application.Features.Leave.Queries;
using Hrms.Domain.Common;
using Hrms.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hrms.UnitTests.Application;

public class LeaveWorkflowTests : IDisposable
{
    private readonly TestHarness _h = new();

    // Clock is Monday 7 Dec 2026.
    private static readonly DateOnly Mon14 = new(2026, 12, 14);

    private ApplyLeaveCommand Apply(DateOnly start, DateOnly end) => new()
    {
        LeaveTypeId = _h.Casual.Id, StartDate = start, EndDate = end, Reason = "Personal"
    };

    [Fact]
    public async Task Apply_counts_working_days_only()
    {
        _h.SignInAs(_h.Staff);

        // Thu 24 → Mon 28 Dec: Thu, (Fri 25 holiday), (Sat), (Sun), Mon = 2 days
        var id = await _h.Send(Apply(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 28)));

        var leave = await _h.Query(db => db.LeaveRequests.SingleAsync(r => r.Id == id));
        Assert.Equal(2, leave.TotalDays);
        Assert.Equal(LeaveStatus.Pending, leave.Status);
    }

    [Fact]
    public async Task Apply_in_the_past_fails_validation()
    {
        _h.SignInAs(_h.Staff);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => _h.Send(Apply(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1))));
        Assert.Contains(nameof(ApplyLeaveCommand.StartDate), ex.Errors.Keys);
    }

    [Fact]
    public async Task Apply_exceeding_max_consecutive_days_is_rejected()
    {
        _h.SignInAs(_h.Staff);
        // Mon–Thu = 4 working days; Casual Leave allows 3.
        await Assert.ThrowsAsync<DomainException>(() => _h.Send(Apply(Mon14, Mon14.AddDays(3))));
    }

    [Fact]
    public async Task Overlapping_request_is_rejected()
    {
        _h.SignInAs(_h.Staff);
        await _h.Send(Apply(Mon14, Mon14.AddDays(1)));

        var ex = await Assert.ThrowsAsync<DomainException>(() => _h.Send(Apply(Mon14.AddDays(1), Mon14.AddDays(2))));
        Assert.Contains("overlaps", ex.Message);
    }

    [Fact]
    public async Task Pending_days_count_against_available_balance()
    {
        _h.SignInAs(_h.Staff);
        // 12 days allocated. Pending: 3 + 3 + 3 + 2 + 1 = 12 → any further day must fail.
        await _h.Send(Apply(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16)));
        await _h.Send(Apply(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 23)));
        await _h.Send(Apply(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 30)));
        await _h.Send(Apply(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 18)));
        await _h.Send(Apply(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 24)));

        var ex = await Assert.ThrowsAsync<DomainException>(() => _h.Send(Apply(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31))));
        Assert.Contains("Insufficient", ex.Message);
    }

    [Fact]
    public async Task Manager_approval_deducts_balance()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14.AddDays(1)));

        _h.SignInAs(_h.Manager, "Manager");
        await _h.Send(new ApproveLeaveCommand { Id = id, Comment = "OK" });

        var balance = await _h.Query(db => db.LeaveBalances.SingleAsync(b => b.EmployeeId == _h.Staff.Id));
        Assert.Equal(2, balance.Used);
        var leave = await _h.Query(db => db.LeaveRequests.SingleAsync(r => r.Id == id));
        Assert.Equal(LeaveStatus.Approved, leave.Status);
        Assert.Equal(_h.Manager.Id, leave.ReviewedById);
    }

    [Fact]
    public async Task Non_manager_without_hr_role_cannot_approve()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14));

        _h.SignInAs(_h.Hr, "Manager"); // not Sam's manager and not HR
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _h.Send(new ApproveLeaveCommand { Id = id }));
    }

    [Fact]
    public async Task Hr_can_approve_any_request()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14));

        _h.SignInAs(_h.Hr, TestHarness.HrRole);
        await _h.Send(new ApproveLeaveCommand { Id = id });

        var leave = await _h.Query(db => db.LeaveRequests.SingleAsync(r => r.Id == id));
        Assert.Equal(LeaveStatus.Approved, leave.Status);
    }

    [Fact]
    public async Task Reject_without_comment_fails_validation()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14));

        _h.SignInAs(_h.Manager, "Manager");
        await Assert.ThrowsAsync<ValidationException>(() => _h.Send(new RejectLeaveCommand { Id = id, Comment = "" }));
    }

    [Fact]
    public async Task Cancelling_approved_leave_restores_balance()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14.AddDays(2)));
        _h.SignInAs(_h.Manager, "Manager");
        await _h.Send(new ApproveLeaveCommand { Id = id });

        _h.SignInAs(_h.Staff);
        await _h.Send(new CancelLeaveCommand(id));

        var balance = await _h.Query(db => db.LeaveBalances.SingleAsync(b => b.EmployeeId == _h.Staff.Id));
        Assert.Equal(0, balance.Used);
    }

    [Fact]
    public async Task Cannot_cancel_someone_elses_request()
    {
        _h.SignInAs(_h.Staff);
        var id = await _h.Send(Apply(Mon14, Mon14));

        _h.SignInAs(_h.Manager, "Manager");
        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _h.Send(new CancelLeaveCommand(id)));
    }

    [Fact]
    public async Task Pending_approvals_show_only_direct_reports_for_managers()
    {
        _h.SignInAs(_h.Staff);
        await _h.Send(Apply(Mon14, Mon14));
        _h.SignInAs(_h.Hr);
        await _h.Send(Apply(Mon14, Mon14));

        _h.SignInAs(_h.Manager, "Manager");
        var forManager = await _h.Send(new GetPendingApprovalsQuery());
        Assert.Single(forManager);
        Assert.Equal(_h.Staff.Id, forManager[0].EmployeeId);

        _h.SignInAs(_h.Manager, TestHarness.HrRole);
        var forHr = await _h.Send(new GetPendingApprovalsQuery());
        Assert.Equal(2, forHr.Count);
    }

    [Fact]
    public async Task Balance_query_reports_pending_and_available()
    {
        _h.SignInAs(_h.Staff);
        await _h.Send(Apply(Mon14, Mon14.AddDays(1)));

        var balances = await _h.Send(new GetLeaveBalancesQuery());
        var cl = Assert.Single(balances);
        Assert.Equal(12, cl.Allocated);
        Assert.Equal(2, cl.Pending);
        Assert.Equal(10, cl.Available);
    }

    public void Dispose() => _h.Dispose();
}
