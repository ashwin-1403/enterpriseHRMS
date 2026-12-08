using FluentValidation;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Entities;
using Hrms.Domain.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Commands;

public sealed class CreateEmployeeCommand : EmployeeCommandBase, IRequest<Guid>
{
    public DateOnly DateOfJoining { get; set; }

    protected override Guid CurrentId => Guid.Empty;
}

internal sealed class CreateEmployeeCommandValidator : EmployeeCommandValidatorBase<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator(IApplicationDbContext db, IDateTimeProvider clock) : base(db, clock)
    {
        RuleFor(x => x.DateOfJoining)
            .NotEmpty()
            .LessThanOrEqualTo(_ => clock.Today.AddMonths(3))
            .WithMessage("Date of joining cannot be more than 3 months in the future.");
    }
}

/// <summary>
/// Onboards an employee: generates the next employee code and allocates pro-rated
/// leave balances for the current year in the same transaction.
/// </summary>
internal sealed class CreateEmployeeCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    : IRequestHandler<CreateEmployeeCommand, Guid>
{
    public async Task<Guid> Handle(CreateEmployeeCommand request, CancellationToken ct)
    {
        var code = await GenerateEmployeeCodeAsync(ct);

        var employee = new Employee(code, request.FirstName, request.LastName, request.Email,
            request.DateOfJoining, request.DepartmentId, request.Designation, request.EmploymentType);

        employee.UpdateProfile(request.FirstName, request.LastName, request.Email, request.Phone,
            request.DateOfBirth, request.Gender, request.DepartmentId, request.Designation,
            request.EmploymentType, request.ManagerId);

        db.Employees.Add(employee);

        var year = clock.Today.Year;
        var leaveTypes = await db.LeaveTypes.AsNoTracking().ToListAsync(ct);
        foreach (var type in leaveTypes)
        {
            var allocation = LeavePolicy.ProRate(type.AnnualAllocation, request.DateOfJoining, year);
            db.LeaveBalances.Add(new LeaveBalance(employee.Id, type.Id, year, allocation));
        }

        await db.SaveChangesAsync(ct);
        return employee.Id;
    }

    private async Task<string> GenerateEmployeeCodeAsync(CancellationToken ct)
    {
        // Includes soft-deleted rows so a code is never reused.
        var codes = await db.Employees.IgnoreQueryFilters()
            .Where(e => e.EmployeeCode.StartsWith("EMP"))
            .Select(e => e.EmployeeCode)
            .ToListAsync(ct);

        var max = codes
            .Select(c => int.TryParse(c.AsSpan(3), out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"EMP{max + 1:D4}";
    }
}
