using FluentValidation;
using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Commands;

/// <summary>Off-boards an employee: marks them inactive and withdraws their pending leave requests.</summary>
public sealed class DeactivateEmployeeCommand : IRequest
{
    public Guid Id { get; set; }
    public DateOnly ExitDate { get; set; }
}

internal sealed class DeactivateEmployeeCommandValidator : AbstractValidator<DeactivateEmployeeCommand>
{
    public DeactivateEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ExitDate).NotEmpty();
    }
}

internal sealed class DeactivateEmployeeCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    : IRequestHandler<DeactivateEmployeeCommand>
{
    public async Task Handle(DeactivateEmployeeCommand request, CancellationToken ct)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == request.Id, ct)
                       ?? throw new NotFoundException("Employee", request.Id);

        employee.Deactivate(request.ExitDate);

        var pending = await db.LeaveRequests
            .Where(r => r.EmployeeId == employee.Id && r.Status == LeaveStatus.Pending)
            .ToListAsync(ct);
        foreach (var leave in pending)
            leave.Cancel(clock.Today);

        await db.SaveChangesAsync(ct);
    }
}
