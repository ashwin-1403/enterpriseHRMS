using Hrms.Application.Common.Exceptions;
using Hrms.Application.Features.Employees.Commands;
using Hrms.Application.Features.Employees.Queries;
using Hrms.Domain.Common;
using Hrms.Domain.Enums;
using Hrms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hrms.UnitTests.Application;

public class EmployeeManagementTests : IDisposable
{
    private readonly TestHarness _h = new();

    private CreateEmployeeCommand NewHire(string email = "new.hire@test.local") => new()
    {
        FirstName = "New",
        LastName = "Hire",
        Email = email,
        DepartmentId = _h.Staff.DepartmentId,
        Designation = "Engineer",
        DateOfJoining = new DateOnly(2026, 7, 1),
        ManagerId = _h.Manager.Id
    };

    [Fact]
    public async Task Create_generates_next_code_and_prorated_balances()
    {
        _h.SignInAs(_h.Hr, TestHarness.HrRole);

        var id = await _h.Send(NewHire());

        var created = await _h.Query(db => db.Employees.SingleAsync(e => e.Id == id));
        Assert.Equal("EMP0004", created.EmployeeCode);

        var balance = await _h.Query(db => db.LeaveBalances.SingleAsync(b => b.EmployeeId == id));
        Assert.Equal(6, balance.Allocated); // 12 days × 6/12 months (Jul–Dec)
    }

    [Fact]
    public async Task Duplicate_email_fails_validation()
    {
        _h.SignInAs(_h.Hr, TestHarness.HrRole);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => _h.Send(NewHire("SAM@test.local")));
        Assert.Contains(nameof(CreateEmployeeCommand.Email), ex.Errors.Keys);
    }

    [Fact]
    public async Task Underage_date_of_birth_fails_validation()
    {
        var cmd = NewHire();
        cmd.DateOfBirth = new DateOnly(2015, 1, 1);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => _h.Send(cmd));
        Assert.Contains(nameof(CreateEmployeeCommand.DateOfBirth), ex.Errors.Keys);
    }

    [Fact]
    public async Task Circular_reporting_line_is_rejected()
    {
        // Sam reports to Maya; making Maya report to Sam would form a loop.
        var cmd = new UpdateEmployeeCommand
        {
            Id = _h.Manager.Id,
            FirstName = "Maya",
            LastName = "Manager",
            Email = "maya@test.local",
            DepartmentId = _h.Manager.DepartmentId,
            Designation = "Lead",
            ManagerId = _h.Staff.Id
        };
        await Assert.ThrowsAsync<DomainException>(() => _h.Send(cmd));
    }

    [Fact]
    public async Task Deactivate_withdraws_pending_leave()
    {
        _h.SignInAs(_h.Staff);
        await _h.Send(new Hrms.Application.Features.Leave.Commands.ApplyLeaveCommand
        {
            LeaveTypeId = _h.Casual.Id, StartDate = new DateOnly(2026, 12, 14), EndDate = new DateOnly(2026, 12, 14), Reason = "x"
        });

        _h.SignInAs(_h.Hr, TestHarness.HrRole);
        await _h.Send(new DeactivateEmployeeCommand { Id = _h.Staff.Id, ExitDate = new DateOnly(2026, 12, 31) });

        var staff = await _h.Query(db => db.Employees.SingleAsync(e => e.Id == _h.Staff.Id));
        Assert.Equal(EmploymentStatus.Inactive, staff.Status);
        var statuses = await _h.Query(db => db.LeaveRequests.Where(r => r.EmployeeId == _h.Staff.Id).Select(r => r.Status).ToListAsync());
        Assert.All(statuses, s => Assert.Equal(LeaveStatus.Cancelled, s));
    }

    [Fact]
    public async Task Directory_search_filters_and_pages()
    {
        var all = await _h.Send(new GetEmployeesQuery { PageSize = 2 });
        Assert.Equal(3, all.TotalCount);
        Assert.Equal(2, all.Items.Count);
        Assert.Equal(2, all.TotalPages);

        var search = await _h.Send(new GetEmployeesQuery { Search = "sam" });
        Assert.Equal("Sam Staff", Assert.Single(search.Items).FullName);
    }

    [Fact]
    public async Task Get_by_id_returns_direct_reports()
    {
        var details = await _h.Send(new GetEmployeeByIdQuery(_h.Manager.Id));
        Assert.Equal(_h.Staff.Id, Assert.Single(details.DirectReports).Id);
    }

    [Fact]
    public async Task Get_unknown_employee_throws_not_found() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _h.Send(new GetEmployeeByIdQuery(Guid.NewGuid())));

    [Fact]
    public async Task Audit_fields_are_stamped_and_deletes_are_soft()
    {
        _h.SignInAs(_h.Hr, TestHarness.HrRole);
        var id = await _h.Send(NewHire());

        var created = await _h.Query(db => db.Employees.SingleAsync(e => e.Id == id));
        Assert.Equal("user-hr", created.CreatedBy);

        await _h.Query(async db =>
        {
            db.Employees.Remove(await db.Employees.SingleAsync(e => e.Id == id));
            return await db.SaveChangesAsync();
        });

        Assert.False(await _h.Query(db => db.Employees.AnyAsync(e => e.Id == id)));
        Employee? raw = await _h.Query(db => db.Employees.IgnoreQueryFilters().SingleOrDefaultAsync(e => e.Id == id));
        Assert.True(raw!.IsDeleted);
    }

    public void Dispose() => _h.Dispose();
}
