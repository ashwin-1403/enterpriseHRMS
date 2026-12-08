using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Models;
using Hrms.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Queries;

/// <summary>Departments for drop-downs.</summary>
public sealed record GetDepartmentLookupQuery : IRequest<IReadOnlyList<LookupDto>>;

/// <summary>Active employees eligible to be selected as a reporting manager.</summary>
public sealed record GetManagerLookupQuery(Guid? ExcludeEmployeeId = null) : IRequest<IReadOnlyList<LookupDto>>;

internal sealed class LookupQueryHandlers(IApplicationDbContext db)
    : IRequestHandler<GetDepartmentLookupQuery, IReadOnlyList<LookupDto>>,
      IRequestHandler<GetManagerLookupQuery, IReadOnlyList<LookupDto>>
{
    public async Task<IReadOnlyList<LookupDto>> Handle(GetDepartmentLookupQuery request, CancellationToken ct) =>
        await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new LookupDto(d.Id, d.Name))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LookupDto>> Handle(GetManagerLookupQuery request, CancellationToken ct) =>
        await db.Employees
            .AsNoTracking()
            .Where(e => e.Status != EmploymentStatus.Inactive && e.Id != request.ExcludeEmployeeId)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Select(e => new LookupDto(e.Id, e.FirstName + " " + e.LastName + " (" + e.EmployeeCode + ")"))
            .ToListAsync(ct);
}
