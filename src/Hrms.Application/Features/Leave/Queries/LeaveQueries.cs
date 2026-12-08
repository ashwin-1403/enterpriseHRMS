using Hrms.Application.Common.Extensions;
using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Leave.Queries;

/// <summary>The signed-in employee's own leave history.</summary>
public sealed record GetMyLeaveRequestsQuery(LeaveStatus? Status = null) : IRequest<IReadOnlyList<LeaveRequestDto>>;

/// <summary>Leave requests waiting for the signed-in user's decision.</summary>
public sealed record GetPendingApprovalsQuery : IRequest<IReadOnlyList<LeaveRequestDto>>;

/// <summary>Balances for the signed-in employee (EmployeeId null) or a specific employee.</summary>
public sealed record GetLeaveBalancesQuery(Guid? EmployeeId = null, int? Year = null) : IRequest<IReadOnlyList<LeaveBalanceDto>>;

public sealed record GetLeaveTypesQuery : IRequest<IReadOnlyList<LeaveTypeDto>>;

internal sealed class LeaveQueryHandlers(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<GetMyLeaveRequestsQuery, IReadOnlyList<LeaveRequestDto>>,
      IRequestHandler<GetPendingApprovalsQuery, IReadOnlyList<LeaveRequestDto>>,
      IRequestHandler<GetLeaveBalancesQuery, IReadOnlyList<LeaveBalanceDto>>,
      IRequestHandler<GetLeaveTypesQuery, IReadOnlyList<LeaveTypeDto>>
{
    public async Task<IReadOnlyList<LeaveRequestDto>> Handle(GetMyLeaveRequestsQuery request, CancellationToken ct)
    {
        var me = await db.GetCurrentEmployeeAsync(currentUser, ct);

        var query = db.LeaveRequests.AsNoTracking().Where(r => r.EmployeeId == me.Id);
        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status);

        return await query
            .OrderByDescending(r => r.StartDate)
            .Select(LeaveProjections.ToDto)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> Handle(GetPendingApprovalsQuery request, CancellationToken ct)
    {
        var me = await db.GetCurrentEmployeeAsync(currentUser, ct);
        var isHr = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.HRManager);

        var query = db.LeaveRequests.AsNoTracking()
            .Where(r => r.Status == LeaveStatus.Pending && r.EmployeeId != me.Id);

        if (!isHr)
            query = query.Where(r => r.Employee!.ManagerId == me.Id);

        return await query
            .OrderBy(r => r.StartDate)
            .Select(LeaveProjections.ToDto)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalancesQuery request, CancellationToken ct)
    {
        var me = await db.GetCurrentEmployeeAsync(currentUser, ct);
        var employeeId = request.EmployeeId ?? me.Id;

        if (employeeId != me.Id && !currentUser.IsInRole(Roles.Admin) && !currentUser.IsInRole(Roles.HRManager))
        {
            var isManager = await db.Employees.AnyAsync(e => e.Id == employeeId && e.ManagerId == me.Id, ct);
            if (!isManager)
                throw new Common.Exceptions.ForbiddenAccessException("You cannot view another employee's leave balance.");
        }

        var year = request.Year ?? clock.Today.Year;

        var pendingByType = await db.LeaveRequests
            .Where(r => r.EmployeeId == employeeId && r.Status == LeaveStatus.Pending && r.StartDate.Year == year)
            .GroupBy(r => r.LeaveTypeId)
            .Select(g => new { LeaveTypeId = g.Key, Days = g.Sum(r => r.TotalDays) })
            .ToDictionaryAsync(x => x.LeaveTypeId, x => x.Days, ct);

        var balances = await db.LeaveBalances.AsNoTracking()
            .Where(b => b.EmployeeId == employeeId && b.Year == year)
            .Include(b => b.LeaveType)
            .OrderBy(b => b.LeaveType!.Name)
            .ToListAsync(ct);

        return balances.Select(b =>
        {
            var pending = pendingByType.GetValueOrDefault(b.LeaveTypeId);
            return new LeaveBalanceDto(b.LeaveTypeId, b.LeaveType!.Code, b.LeaveType.Name, b.LeaveType.IsPaid,
                b.Year, b.Allocated, b.Used, pending, b.Remaining - pending);
        }).ToList();
    }

    public async Task<IReadOnlyList<LeaveTypeDto>> Handle(GetLeaveTypesQuery request, CancellationToken ct) =>
        await db.LeaveTypes.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new LeaveTypeDto(t.Id, t.Code, t.Name, t.AnnualAllocation, t.IsPaid, t.MaxConsecutiveDays))
            .ToListAsync(ct);
}
