using Hrms.Application.Common.Exceptions;
using Hrms.Application.Common.Interfaces;
using Hrms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hrms.Application.Common.Extensions;

public static class CurrentEmployeeExtensions
{
    /// <summary>Resolves the employee record linked to the signed-in user's login.</summary>
    public static async Task<Employee> GetCurrentEmployeeAsync(
        this IApplicationDbContext db, ICurrentUserService currentUser, CancellationToken ct)
    {
        if (!currentUser.IsAuthenticated || string.IsNullOrEmpty(currentUser.UserId))
            throw new ForbiddenAccessException("You must be signed in.");

        return await db.Employees.FirstOrDefaultAsync(e => e.UserId == currentUser.UserId, ct)
               ?? throw new ForbiddenAccessException("Your login is not linked to an employee profile.");
    }
}
