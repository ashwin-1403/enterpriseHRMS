using FluentValidation;
using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Extensions;
using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Domain.Common;
using Hrms.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Leave.Commands;

public sealed class ApproveLeaveCommand : IRequest
{
    public Guid Id { get; set; }
    public string? Comment { get; set; }
}

public sealed class RejectLeaveCommand : IRequest
{
    public Guid Id { get; set; }
    public string Comment { get; set; } = string.Empty;
}

internal sealed class ApproveLeaveCommandValidator : AbstractValidator<ApproveLeaveCommand>
{
    public ApproveLeaveCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(500);
    }
}

internal sealed class RejectLeaveCommandValidator : AbstractValidator<RejectLeaveCommand>
{
    public RejectLeaveCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Comment).NotEmpty().WithMessage("Please give a reason for rejecting.").MaximumLength(500);
    }
}

/// <summary>
/// Approval authority: Admin and HR Manager can review any request;
/// otherwise only the applicant's direct reporting manager can.
/// Approving deducts the days from the employee's balance in the same transaction.
/// </summary>
internal sealed class ReviewLeaveCommandHandlers(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<ApproveLeaveCommand>, IRequestHandler<RejectLeaveCommand>
{
    public async Task Handle(ApproveLeaveCommand request, CancellationToken ct)
    {
        var (leave, reviewer) = await LoadForReviewAsync(request.Id, ct);

        var balance = await db.LeaveBalances.FirstOrDefaultAsync(b =>
                          b.EmployeeId == leave.EmployeeId &&
                          b.LeaveTypeId == leave.LeaveTypeId &&
                          b.Year == leave.StartDate.Year, ct)
                      ?? throw new DomainException("No leave balance exists for this leave type and year.");

        leave.Approve(reviewer.Id, clock.UtcNow, request.Comment);
        balance.Consume(leave.TotalDays);

        await db.SaveChangesAsync(ct);
    }

    public async Task Handle(RejectLeaveCommand request, CancellationToken ct)
    {
        var (leave, reviewer) = await LoadForReviewAsync(request.Id, ct);
        leave.Reject(reviewer.Id, clock.UtcNow, request.Comment);
        await db.SaveChangesAsync(ct);
    }

    private async Task<(LeaveRequest Leave, Employee Reviewer)> LoadForReviewAsync(Guid id, CancellationToken ct)
    {
        var reviewer = await db.GetCurrentEmployeeAsync(currentUser, ct);

        var leave = await db.LeaveRequests
                        .Include(r => r.Employee)
                        .FirstOrDefaultAsync(r => r.Id == id, ct)
                    ?? throw new NotFoundException("Leave request", id);

        var isHr = currentUser.IsInRole(Roles.Admin) || currentUser.IsInRole(Roles.HRManager);
        var isReportingManager = leave.Employee?.ManagerId == reviewer.Id;
        if (!isHr && !isReportingManager)
            throw new ForbiddenAccessException("Only the employee's reporting manager or HR can review this request.");

        return (leave, reviewer);
    }
}
