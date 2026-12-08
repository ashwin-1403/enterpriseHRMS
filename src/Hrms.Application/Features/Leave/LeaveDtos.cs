using Hrms.Domain.Enums;

namespace Hrms.Application.Features.Leave;

public sealed record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string LeaveTypeName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalDays,
    string Reason,
    LeaveStatus Status,
    string? ReviewedByName,
    DateTime? ReviewedAtUtc,
    string? ReviewerComment,
    DateTime AppliedAtUtc);

public sealed record LeaveBalanceDto(
    Guid LeaveTypeId,
    string LeaveTypeCode,
    string LeaveTypeName,
    bool IsPaid,
    int Year,
    decimal Allocated,
    decimal Used,
    decimal Pending,
    decimal Available);

public sealed record LeaveTypeDto(Guid Id, string Code, string Name, decimal AnnualAllocation, bool IsPaid, int? MaxConsecutiveDays);
