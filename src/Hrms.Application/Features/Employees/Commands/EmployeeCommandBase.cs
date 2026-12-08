using FluentValidation;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Commands;

/// <summary>Fields shared by the create and update employee commands (also used as the MVC form model).</summary>
public abstract class EmployeeCommandBase
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public Guid DepartmentId { get; set; }
    public string Designation { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;
    public Guid? ManagerId { get; set; }

    /// <summary>Id of the employee being edited; empty for a new employee.</summary>
    protected abstract Guid CurrentId { get; }

    internal Guid ExistingId => CurrentId;
}

internal abstract class EmployeeCommandValidatorBase<T> : AbstractValidator<T> where T : EmployeeCommandBase
{
    protected EmployeeCommandValidatorBase(IApplicationDbContext db, IDateTimeProvider clock)
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Designation).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress().MaximumLength(256)
            .MustAsync(async (cmd, email, ct) =>
            {
                var normalized = email.Trim().ToLowerInvariant();
                return !await db.Employees.AnyAsync(e => e.Email == normalized && e.Id != cmd.ExistingId, ct);
            })
            .WithMessage("Another employee already uses this email address.");

        RuleFor(x => x.Phone)
            .Matches(@"^\+?[0-9\s\-]{7,20}$").When(x => !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("Phone number must contain 7-20 digits.");

        RuleFor(x => x.DateOfBirth)
            .Must(dob => dob!.Value <= clock.Today.AddYears(-18))
            .When(x => x.DateOfBirth.HasValue)
            .WithMessage("Employee must be at least 18 years old.");

        RuleFor(x => x.EmploymentType).IsInEnum();
        RuleFor(x => x.Gender).IsInEnum().When(x => x.Gender.HasValue);

        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Department is required.")
            .MustAsync((id, ct) => db.Departments.AnyAsync(d => d.Id == id, ct))
            .WithMessage("Selected department does not exist.");

        RuleFor(x => x.ManagerId)
            .MustAsync(async (cmd, managerId, ct) =>
                await db.Employees.AnyAsync(e => e.Id == managerId && e.Status != EmploymentStatus.Inactive, ct))
            .When(x => x.ManagerId.HasValue)
            .WithMessage("Selected manager does not exist or is inactive.");
    }
}
