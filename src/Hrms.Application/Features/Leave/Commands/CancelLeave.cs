using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Extensions;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Leave.Commands;

/// <summary>Employee withdraws their own request; approved days are credited back to the balance.</summary>
public sealed record CancelLeaveCommand(Guid Id) : IRequest;

internal sealed class CancelLeaveCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IDateTimeProvider clock) : IRequestHandler<CancelLeaveCommand>
{
    public async Task Handle(CancelLeaveCommand request, CancellationToken ct)
    {
        var employee = await db.GetCurrentEmployeeAsync(currentUser, ct);

        var leave = await db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == request.Id, ct)
                    ?? throw new NotFoundException("Leave request", request.Id);

        if (leave.EmployeeId != employee.Id)
            throw new ForbiddenAccessException("You can only cancel your own leave requests.");

        var wasApproved = leave.Cancel(clock.Today);
        if (wasApproved)
        {
            var balance = await db.LeaveBalances.FirstOrDefaultAsync(b =>
                              b.EmployeeId == leave.EmployeeId &&
                              b.LeaveTypeId == leave.LeaveTypeId &&
                              b.Year == leave.StartDate.Year, ct)
                          ?? throw new DomainException("Leave balance record is missing.");
            balance.Restore(leave.TotalDays);
        }

        await db.SaveChangesAsync(ct);
    }
}
