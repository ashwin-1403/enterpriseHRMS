using Hrms.Domain.Enums;

namespace Hrms.Application.Features.Employees;

public sealed record EmployeeListItemDto(
    Guid Id,
    string EmployeeCode,
    string FullName,
    string Email,
    string Designation,
    string DepartmentName,
    string? ManagerName,
    DateOnly DateOfJoining,
    EmploymentStatus Status);

public sealed record EmployeeDetailsDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? Phone,
    DateOnly? DateOfBirth,
    Gender? Gender,
    DateOnly DateOfJoining,
    DateOnly? DateOfExit,
    string Designation,
    EmploymentType EmploymentType,
    EmploymentStatus Status,
    Guid DepartmentId,
    string DepartmentName,
    Guid? ManagerId,
    string? ManagerName,
    bool HasLoginAccount,
    IReadOnlyList<DirectReportDto> DirectReports);

public sealed record DirectReportDto(Guid Id, string EmployeeCode, string FullName, string Designation);
