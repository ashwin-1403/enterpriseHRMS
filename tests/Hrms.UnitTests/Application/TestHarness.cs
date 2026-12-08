using Hrms.Application;
using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Domain.Entities;
using Hrms.Infrastructure.Persistence;
using Hrms.Infrastructure.Persistence.Interceptors;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrms.UnitTests.Application;

public sealed class FakeClock : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc); // Monday
    public DateOnly Today => DateOnly.FromDateTime(UtcNow);
}

public sealed class FakeCurrentUser : ICurrentUserService
{
    public string? UserId { get; set; }
    public string? UserName => UserId;
    public bool IsAuthenticated => UserId is not null;
    public HashSet<string> Roles { get; } = [];
    public bool IsInRole(string role) => Roles.Contains(role);
}

/// <summary>
/// Real MediatR pipeline (validators + handlers) over an isolated in-memory database,
/// with a small org: Manager ← Employee, plus an HR user.
/// </summary>
public sealed class TestHarness : IDisposable
{
    private readonly ServiceProvider _provider;

    public FakeClock Clock { get; } = new();
    public FakeCurrentUser User { get; } = new();

    public Employee Manager { get; private set; } = null!;
    public Employee Staff { get; private set; } = null!;
    public Employee Hr { get; private set; } = null!;
    public LeaveType Casual { get; private set; } = null!;

    public TestHarness()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDateTimeProvider>(Clock);
        services.AddSingleton<ICurrentUserService>(User);
        services.AddScoped<AuditableEntityInterceptor>();
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<ApplicationDbContext>((sp, o) => o
            .UseInMemoryDatabase(dbName)
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddApplication();
        _provider = services.BuildServiceProvider();

        Seed();
    }

    public ApplicationDbContext Db => _provider.GetRequiredService<ApplicationDbContext>();

    public async Task<T> Send<T>(IRequest<T> request)
    {
        using var scope = _provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task Send(IRequest request)
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task<T> Query<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        using var scope = _provider.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public void SignInAs(Employee employee, params string[] roles)
    {
        User.UserId = employee.UserId;
        User.Roles.Clear();
        foreach (var r in roles) User.Roles.Add(r);
    }

    private void Seed()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var dept = new Department("ENG", "Engineering");
        db.Departments.Add(dept);
        Casual = new LeaveType("CL", "Casual Leave", 12, maxConsecutiveDays: 3);
        db.LeaveTypes.Add(Casual);

        Manager = new Employee("EMP0001", "Maya", "Manager", "maya@test.local", new DateOnly(2020, 1, 1), dept.Id, "Lead");
        Manager.LinkUserAccount("user-manager");
        Staff = new Employee("EMP0002", "Sam", "Staff", "sam@test.local", new DateOnly(2021, 1, 1), dept.Id, "Dev");
        Staff.UpdateProfile("Sam", "Staff", "sam@test.local", null, null, null, dept.Id, "Dev",
            Hrms.Domain.Enums.EmploymentType.FullTime, Manager.Id);
        Staff.LinkUserAccount("user-staff");
        Hr = new Employee("EMP0003", "Hana", "HR", "hana@test.local", new DateOnly(2019, 1, 1), dept.Id, "HR");
        Hr.LinkUserAccount("user-hr");
        db.Employees.AddRange(Manager, Staff, Hr);

        foreach (var e in new[] { Manager, Staff, Hr })
            db.LeaveBalances.Add(new LeaveBalance(e.Id, Casual.Id, 2026, 12));

        db.Holidays.Add(new Holiday(new DateOnly(2026, 12, 25), "Christmas"));
        db.SaveChanges();
    }

    public void Dispose() => _provider.Dispose();

    public static readonly string HrRole = Roles.HRManager;
}
