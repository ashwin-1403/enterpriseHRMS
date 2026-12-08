using FluentValidation;
using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Common;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Commands;

public sealed class UpdateEmployeeCommand : EmployeeCommandBase, IRequest
{
    public Guid Id { get; set; }
    public EmploymentStatus Status { get; set; } = EmploymentStatus.Active;

    protected override Guid CurrentId => Id;
}

internal sealed class UpdateEmployeeCommandValidator : EmployeeCommandValidatorBase<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator(IApplicationDbContext db, IDateTimeProvider clock) : base(db, clock)
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ManagerId)
            .NotEqual(x => x.Id).When(x => x.ManagerId.HasValue)
            .WithMessage("An employee cannot report to themselves.");
        RuleFor(x => x.Status)
            .IsInEnum()
            .NotEqual(EmploymentStatus.Inactive)
            .WithMessage("Use the Deactivate action to mark an employee as inactive.");
    }
}

internal sealed class UpdateEmployeeCommandHandler(IApplicationDbContext db) : IRequestHandler<UpdateEmployeeCommand>
{
    public async Task Handle(UpdateEmployeeCommand request, CancellationToken ct)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == request.Id, ct)
                       ?? throw new NotFoundException("Employee", request.Id);

        if (employee.Status == EmploymentStatus.Inactive)
            throw new DomainException("Inactive employees cannot be edited.");

        if (request.ManagerId.HasValue && await CreatesReportingCycleAsync(employee.Id, request.ManagerId.Value, ct))
            throw new DomainException("This manager assignment would create a circular reporting line.");

        employee.UpdateProfile(request.FirstName, request.LastName, request.Email, request.Phone,
            request.DateOfBirth, request.Gender, request.DepartmentId, request.Designation,
            request.EmploymentType, request.ManagerId);
        employee.ChangeStatus(request.Status);

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Walks up the proposed manager's chain to make sure it never reaches this employee.</summary>
    private async Task<bool> CreatesReportingCycleAsync(Guid employeeId, Guid managerId, CancellationToken ct)
    {
        var visited = new HashSet<Guid>();
        Guid? current = managerId;
        while (current.HasValue && visited.Add(current.Value))
        {
            if (current.Value == employeeId)
                return true;
            current = await db.Employees.Where(e => e.Id == current.Value).Select(e => e.ManagerId).FirstOrDefaultAsync(ct);
        }
        return false;
    }
}
