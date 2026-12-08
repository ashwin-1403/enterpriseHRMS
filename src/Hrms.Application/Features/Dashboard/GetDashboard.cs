using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Dashboard;

public sealed record DashboardDto(
    int TotalEmployees,
    int ActiveEmployees,
    int Departments,
    int OnLeaveToday,
    int PendingApprovals,
    int NewJoinersThisMonth,
    IReadOnlyList<DepartmentHeadcountDto> HeadcountByDepartment);

public sealed record DepartmentHeadcountDto(string Department, int Headcount);

public sealed record GetDashboardQuery : IRequest<DashboardDto>;

internal sealed class GetDashboardQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IDateTimeProvider clock) : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var today = clock.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var isHr = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.HRManager);

        var total = await db.Employees.CountAsync(ct);
        var active = await db.Employees.CountAsync(e => e.Status != EmploymentStatus.Inactive, ct);
        var departments = await db.Departments.CountAsync(ct);
        var onLeave = await db.LeaveRequests.CountAsync(r =>
            r.Status == LeaveStatus.Approved && r.StartDate <= today && r.EndDate >= today, ct);
        var newJoiners = await db.Employees.CountAsync(e => e.DateOfJoining >= monthStart && e.DateOfJoining <= today, ct);

        var me = await db.Employees.Where(e => e.UserId == currentUser.UserId).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(ct);
        var pendingQuery = db.LeaveRequests.Where(r => r.Status == LeaveStatus.Pending && r.EmployeeId != me);
        if (!isHr)
            pendingQuery = pendingQuery.Where(r => r.Employee!.ManagerId == me);
        var pending = me is null ? 0 : await pendingQuery.CountAsync(ct);

        var headcount = await db.Departments
            .Select(d => new DepartmentHeadcountDto(d.Name, d.Employees.Count(e => e.Status != EmploymentStatus.Inactive)))
            .OrderByDescending(d => d.Headcount)
            .ToListAsync(ct);

        return new DashboardDto(total, active, departments, onLeave, pending, newJoiners, headcount);
    }
}
