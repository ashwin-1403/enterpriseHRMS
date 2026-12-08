using System.ComponentModel.DataAnnotations;
using Hrms.Application.Common.Models;
using Hrms.Application.Features.Employees;
using Hrms.Application.Features.Employees.Queries;
using Hrms.Application.Features.Leave;
using Hrms.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hrms.Web.Models;

public sealed class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed record ErrorViewModel(string RequestId, int StatusCode);

public sealed record EmployeeIndexViewModel(
    GetEmployeesQuery Filter,
    PagedResult<EmployeeListItemDto> Result,
    SelectList Departments);

public sealed record EmployeeDetailsViewModel(
    EmployeeDetailsDto Employee,
    IReadOnlyList<LeaveBalanceDto>? LeaveBalances);

public sealed record MyLeaveViewModel(
    IReadOnlyList<LeaveBalanceDto> Balances,
    IReadOnlyList<LeaveRequestDto> Requests);

public static class DisplayHelpers
{
    public static string BadgeClass(EmploymentStatus status) => status switch
    {
        EmploymentStatus.Active => "text-bg-success",
        EmploymentStatus.OnProbation => "text-bg-info",
        EmploymentStatus.OnNotice => "text-bg-warning",
        _ => "text-bg-secondary"
    };

    public static string BadgeClass(LeaveStatus status) => status switch
    {
        LeaveStatus.Approved => "text-bg-success",
        LeaveStatus.Pending => "text-bg-warning",
        LeaveStatus.Rejected => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    public static string Humanize(Enum value) =>
        System.Text.RegularExpressions.Regex.Replace(value.ToString(), "(?<!^)([A-Z])", " $1");
}
