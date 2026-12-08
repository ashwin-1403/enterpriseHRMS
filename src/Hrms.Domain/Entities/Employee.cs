using Hrms.Domain.Common;
using Hrms.Domain.Enums;

namespace Hrms.Domain.Entities;

public class Employee : AuditableEntity
{
    private Employee() { } // EF Core

    public Employee(
        string employeeCode,
        string firstName,
        string lastName,
        string email,
        DateOnly dateOfJoining,
        Guid departmentId,
        string designation,
        EmploymentType employmentType = EmploymentType.FullTime)
    {
        EmployeeCode = employeeCode.Trim().ToUpperInvariant();
        DateOfJoining = dateOfJoining;
        Status = EmploymentStatus.Active;
        UpdateProfile(firstName, lastName, email, null, null, null, departmentId, designation, employmentType, null);
    }

    public string EmployeeCode { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public Gender? Gender { get; private set; }
    public DateOnly DateOfJoining { get; private set; }
    public DateOnly? DateOfExit { get; private set; }
    public string Designation { get; private set; } = string.Empty;
    public EmploymentType EmploymentType { get; private set; }
    public EmploymentStatus Status { get; private set; }

    public Guid DepartmentId { get; private set; }
    public Department? Department { get; private set; }

    public Guid? ManagerId { get; private set; }
    public Employee? Manager { get; private set; }

    /// <summary>Link to the ASP.NET Identity login account (optional).</summary>
    public string? UserId { get; private set; }

    public ICollection<LeaveBalance> LeaveBalances { get; private set; } = new List<LeaveBalance>();
    public ICollection<LeaveRequest> LeaveRequests { get; private set; } = new List<LeaveRequest>();

    public string FullName => $"{FirstName} {LastName}";
    public bool IsActive => Status is EmploymentStatus.Active or EmploymentStatus.OnProbation or EmploymentStatus.OnNotice;

    public void UpdateProfile(
        string firstName,
        string lastName,
        string email,
        string? phone,
        DateOnly? dateOfBirth,
        Gender? gender,
        Guid departmentId,
        string designation,
        EmploymentType employmentType,
        Guid? managerId)
    {
        if (managerId.HasValue && managerId.Value == Id)
            throw new DomainException("An employee cannot report to themselves.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        DateOfBirth = dateOfBirth;
        Gender = gender;
        DepartmentId = departmentId;
        Designation = designation.Trim();
        EmploymentType = employmentType;
        ManagerId = managerId;
    }

    public void LinkUserAccount(string userId) => UserId = userId;

    public void ChangeStatus(EmploymentStatus status) => Status = status;

    public void Deactivate(DateOnly exitDate)
    {
        if (Status == EmploymentStatus.Inactive)
            throw new DomainException("Employee is already inactive.");
        if (exitDate < DateOfJoining)
            throw new DomainException("Exit date cannot be before the date of joining.");

        Status = EmploymentStatus.Inactive;
        DateOfExit = exitDate;
    }
}
