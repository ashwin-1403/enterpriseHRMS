using FluentValidation;
using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Extensions;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Common;
using Hrms.Domain.Entities;
using Hrms.Domain.Enums;
using Hrms.Domain.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Leave.Commands;

public sealed class ApplyLeaveCommand : IRequest<Guid>
{
    public Guid LeaveTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
}

internal sealed class ApplyLeaveCommandValidator : AbstractValidator<ApplyLeaveCommand>
{
    public ApplyLeaveCommandValidator(IDateTimeProvider clock)
    {
        RuleFor(x => x.LeaveTypeId).NotEmpty().WithMessage("Leave type is required.");
        RuleFor(x => x.StartDate)
            .NotEmpty()
            .GreaterThanOrEqualTo(_ => clock.Today).WithMessage("Leave cannot start in the past.");
        RuleFor(x => x.EndDate)
            .NotEmpty()
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date cannot be before start date.");
        RuleFor(x => x.EndDate)
            .Must((cmd, end) => end.Year == cmd.StartDate.Year)
            .WithMessage("A leave request cannot span two calendar years; please split it.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

/// <summary>
/// Business rules enforced on application:
/// 1. Applicant must be an active employee.
/// 2. Chargeable days exclude weekends and company holidays, and must be &gt; 0.
/// 3. Must not exceed the leave type's max consecutive days.
/// 4. Must not overlap another pending/approved request.
/// 5. Days requested ≤ available balance (allocated − used − already pending).
/// </summary>
internal sealed class ApplyLeaveCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ApplyLeaveCommand, Guid>
{
    public async Task<Guid> Handle(ApplyLeaveCommand request, CancellationToken ct)
    {
        var employee = await db.GetCurrentEmployeeAsync(currentUser, ct);
        if (!employee.IsActive)
            throw new DomainException("Inactive employees cannot apply for leave.");

        var leaveType = await db.LeaveTypes.FirstOrDefaultAsync(t => t.Id == request.LeaveTypeId, ct)
                        ?? throw new NotFoundException("Leave type", request.LeaveTypeId);

        var holidays = await db.Holidays
            .Where(h => h.Date >= request.StartDate && h.Date <= request.EndDate)
            .Select(h => h.Date)
            .ToListAsync(ct);

        var days = WorkingDayCalculator.CountWorkingDays(request.StartDate, request.EndDate, holidays.ToHashSet());
        if (days == 0)
            throw new DomainException("The selected dates fall entirely on weekends or holidays.");

        if (leaveType.MaxConsecutiveDays is { } max && days > max)
            throw new DomainException($"{leaveType.Name} cannot exceed {max} working days per request.");

        var overlaps = await db.LeaveRequests.AnyAsync(r =>
            r.EmployeeId == employee.Id &&
            (r.Status == LeaveStatus.Pending || r.Status == LeaveStatus.Approved) &&
            r.StartDate <= request.EndDate && request.StartDate <= r.EndDate, ct);
        if (overlaps)
            throw new DomainException("You already have a pending or approved leave request that overlaps these dates.");

        var year = request.StartDate.Year;
        var balance = await db.LeaveBalances.FirstOrDefaultAsync(b =>
                          b.EmployeeId == employee.Id && b.LeaveTypeId == leaveType.Id && b.Year == year, ct)
                      ?? throw new DomainException($"No {leaveType.Name} entitlement has been allocated for {year}.");

        var pendingDays = await db.LeaveRequests
            .Where(r => r.EmployeeId == employee.Id && r.LeaveTypeId == leaveType.Id &&
                        r.Status == LeaveStatus.Pending && r.StartDate.Year == year)
            .SumAsync(r => r.TotalDays, ct);

        var available = balance.Remaining - pendingDays;
        if (days > available)
            throw new DomainException(
                $"Insufficient {leaveType.Name} balance. Available: {available} day(s), requested: {days} day(s).");

        var leave = new LeaveRequest(employee.Id, leaveType.Id, request.StartDate, request.EndDate, days, request.Reason);
        db.LeaveRequests.Add(leave);
        await db.SaveChangesAsync(ct);
        return leave.Id;
    }
}
