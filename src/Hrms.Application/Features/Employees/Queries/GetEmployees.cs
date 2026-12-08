using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Models;
using Hrms.Domain.Enums;
using MediatR;

namespace Hrms.Application.Features.Employees.Queries;

/// <summary>Paged, searchable, filterable employee directory.</summary>
public sealed class GetEmployeesQuery : IRequest<PagedResult<EmployeeListItemDto>>
{
    public string? Search { get; set; }
    public Guid? DepartmentId { get; set; }
    public EmploymentStatus? Status { get; set; }
    public string SortBy { get; set; } = "name";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

internal sealed class GetEmployeesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetEmployeesQuery, PagedResult<EmployeeListItemDto>>
{
    public Task<PagedResult<EmployeeListItemDto>> Handle(GetEmployeesQuery request, CancellationToken ct)
    {
        var query = db.Employees.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.Email.Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term) ||
                e.Designation.ToLower().Contains(term));
        }

        if (request.DepartmentId.HasValue)
            query = query.Where(e => e.DepartmentId == request.DepartmentId);

        if (request.Status.HasValue)
            query = query.Where(e => e.Status == request.Status);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "code" => query.OrderBy(e => e.EmployeeCode),
            "department" => query.OrderBy(e => e.Department!.Name).ThenBy(e => e.FirstName),
            "joining" => query.OrderByDescending(e => e.DateOfJoining),
            _ => query.OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
        };

        var projected = query.Select(e => new EmployeeListItemDto(
            e.Id,
            e.EmployeeCode,
            e.FirstName + " " + e.LastName,
            e.Email,
            e.Designation,
            e.Department!.Name,
            e.Manager != null ? e.Manager.FirstName + " " + e.Manager.LastName : null,
            e.DateOfJoining,
            e.Status));

        return PagedResult<EmployeeListItemDto>.CreateAsync(projected, request.Page, request.PageSize, ct);
    }
}
