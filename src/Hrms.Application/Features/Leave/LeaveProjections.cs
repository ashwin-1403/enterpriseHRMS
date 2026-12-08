using System.Linq.Expressions;
using Hrms.Domain.Entities;

namespace Hrms.Application.Features.Leave;

internal static class LeaveProjections
{
    /// <summary>EF-translatable projection shared by every leave request query.</summary>
    public static readonly Expression<Func<LeaveRequest, LeaveRequestDto>> ToDto = r => new LeaveRequestDto(
        r.Id,
        r.EmployeeId,
        r.Employee!.EmployeeCode,
        r.Employee.FirstName + " " + r.Employee.LastName,
        r.LeaveType!.Name,
        r.StartDate,
        r.EndDate,
        r.TotalDays,
        r.Reason,
        r.Status,
        r.ReviewedBy != null ? r.ReviewedBy.FirstName + " " + r.ReviewedBy.LastName : null,
        r.ReviewedAtUtc,
        r.ReviewerComment,
        r.CreatedAtUtc);
}
