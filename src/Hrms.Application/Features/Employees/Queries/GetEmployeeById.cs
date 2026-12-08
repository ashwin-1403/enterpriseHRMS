using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Features.Employees.Queries;

public sealed record GetEmployeeByIdQuery(Guid Id) : IRequest<EmployeeDetailsDto>;

internal sealed class GetEmployeeByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetEmployeeByIdQuery, EmployeeDetailsDto>
{
    public async Task<EmployeeDetailsDto> Handle(GetEmployeeByIdQuery request, CancellationToken ct)
    {
        var e = await db.Employees
                    .AsNoTracking()
                    .Include(x => x.Department)
                    .Include(x => x.Manager)
                    .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
                ?? throw new NotFoundException("Employee", request.Id);

        var reports = await db.Employees
            .AsNoTracking()
            .Where(x => x.ManagerId == e.Id)
            .OrderBy(x => x.FirstName)
            .Select(x => new DirectReportDto(x.Id, x.EmployeeCode, x.FirstName + " " + x.LastName, x.Designation))
            .ToListAsync(ct);

        return new EmployeeDetailsDto(
            e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.FullName, e.Email, e.Phone,
            e.DateOfBirth, e.Gender, e.DateOfJoining, e.DateOfExit, e.Designation,
            e.EmploymentType, e.Status, e.DepartmentId, e.Department?.Name ?? string.Empty,
            e.ManagerId, e.Manager?.FullName, e.UserId is not null, reports);
    }
}
