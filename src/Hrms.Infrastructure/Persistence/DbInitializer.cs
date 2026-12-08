using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Domain.Entities;
using Hrms.Domain.Enums;
using Hrms.Domain.Services;
using Hrms.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hrms.Infrastructure.Persistence;

/// <summary>Applies migrations and seeds reference + demo data. Idempotent: safe to run on every start.</summary>
public sealed class DbInitializer(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IDateTimeProvider clock,
    ILogger<DbInitializer> logger)
{
    public async Task InitialiseAsync()
    {
        if (db.Database.IsRelational())
        {
            logger.LogInformation("Applying database migrations");
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
    }

    public async Task SeedAsync()
    {
        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        if (await db.Departments.AnyAsync())
            return; // already seeded

        logger.LogInformation("Seeding demo data");
        var today = clock.Today;
        var year = today.Year;

        // Departments
        var eng = new Department("ENG", "Engineering", "Product development and platform engineering");
        var hr = new Department("HR", "Human Resources", "People operations, hiring and policy");
        var fin = new Department("FIN", "Finance", "Accounting, payroll and compliance");
        var sales = new Department("SALES", "Sales & Marketing", "Revenue, partnerships and brand");
        var ops = new Department("OPS", "Operations", "IT, facilities and administration");
        db.Departments.AddRange(eng, hr, fin, sales, ops);

        // Leave types
        var casual = new LeaveType("CL", "Casual Leave", 12, isPaid: true, maxConsecutiveDays: 3);
        var sick = new LeaveType("SL", "Sick Leave", 10, isPaid: true);
        var earned = new LeaveType("EL", "Earned Leave", 18, isPaid: true);
        var unpaid = new LeaveType("LWP", "Leave Without Pay", 30, isPaid: false);
        db.LeaveTypes.AddRange(casual, sick, earned, unpaid);

        // Public holidays
        db.Holidays.AddRange(
            new Holiday(new DateOnly(year, 1, 1), "New Year's Day"),
            new Holiday(new DateOnly(year, 1, 26), "Republic Day"),
            new Holiday(new DateOnly(year, 8, 15), "Independence Day"),
            new Holiday(new DateOnly(year, 10, 2), "Gandhi Jayanti"),
            new Holiday(new DateOnly(year, 12, 25), "Christmas Day"));

        // Employees
        var code = 0;
        Employee Emp(string first, string last, Department d, string title, DateOnly joined, Employee? manager = null,
            EmploymentType type = EmploymentType.FullTime)
        {
            var e = new Employee($"EMP{++code:D4}", first, last,
                $"{first}.{last}@hrms.local".ToLowerInvariant(), joined, d.Id, title, type);
            e.UpdateProfile(first, last, e.Email, $"+91 98765 4{code:D4}", new DateOnly(1985 + code % 12, code % 12 + 1, 10),
                code % 2 == 0 ? Gender.Female : Gender.Male, d.Id, title, type, manager?.Id);
            db.Employees.Add(e);
            return e;
        }

        var admin = Emp("System", "Admin", ops, "HRMS Administrator", new DateOnly(2018, 4, 1));
        var priya = Emp("Priya", "Mehta", hr, "HR Manager", new DateOnly(2019, 6, 3));
        var rahul = Emp("Rahul", "Verma", eng, "Engineering Manager", new DateOnly(2019, 9, 16));
        var ananya = Emp("Ananya", "Singh", eng, "Senior Software Engineer", new DateOnly(2021, 2, 1), rahul);
        Emp("Vikram", "Patel", eng, "Software Engineer", new DateOnly(2022, 7, 11), rahul);
        Emp("Sneha", "Iyer", eng, "QA Engineer", new DateOnly(2023, 1, 9), rahul);
        Emp("Arjun", "Nair", eng, "DevOps Engineer", new DateOnly(2023, 11, 20), rahul);
        Emp("Kavya", "Reddy", hr, "Talent Acquisition Specialist", new DateOnly(2022, 3, 14), priya);
        var meera = Emp("Meera", "Joshi", fin, "Finance Manager", new DateOnly(2020, 5, 4));
        Emp("Rohan", "Gupta", fin, "Accountant", new DateOnly(2024, 2, 19), meera);
        var karan = Emp("Karan", "Malhotra", sales, "Sales Director", new DateOnly(2020, 8, 24));
        Emp("Isha", "Kapoor", sales, "Account Executive", new DateOnly(2024, 6, 3), karan);
        Emp("Dev", "Choudhary", sales, "Marketing Intern", new DateOnly(year, Math.Max(1, today.Month - 1), 1), karan, EmploymentType.Intern);
        Emp("Neha", "Bansal", ops, "IT Support Engineer", new DateOnly(2023, 5, 15), admin);

        await db.SaveChangesAsync();

        // Leave balances for the current year
        var employees = await db.Employees.ToListAsync();
        foreach (var e in employees)
            foreach (var t in new[] { casual, sick, earned, unpaid })
                db.LeaveBalances.Add(new LeaveBalance(e.Id, t.Id, year, LeavePolicy.ProRate(t.AnnualAllocation, e.DateOfJoining, year)));
        await db.SaveChangesAsync();

        // Login accounts (one per role) — demo credentials are documented in README.md
        await CreateUserAsync("admin@hrms.local", "Admin@123", admin, Roles.Admin);
        await CreateUserAsync("hr@hrms.local", "Hr@12345", priya, Roles.HRManager);
        await CreateUserAsync("manager@hrms.local", "Manager@123", rahul, Roles.Manager);
        await CreateUserAsync("employee@hrms.local", "Employee@123", ananya, Roles.Employee);

        // Sample leave history for Ananya (reviewed by her manager Rahul)
        var nextMonday = NextWeekday(today.AddDays(7), DayOfWeek.Monday);
        var pending = new LeaveRequest(ananya.Id, casual.Id, nextMonday, nextMonday.AddDays(1), 2, "Family function out of town");
        db.LeaveRequests.Add(pending);

        var balances = await db.LeaveBalances.Where(b => b.EmployeeId == ananya.Id).ToListAsync();
        var pastStart = NextWeekday(new DateOnly(year, 1, 15), DayOfWeek.Wednesday);
        if (pastStart < today)
        {
            var approved = new LeaveRequest(ananya.Id, sick.Id, pastStart, pastStart, 1, "Fever");
            approved.Approve(rahul.Id, clock.UtcNow, "Get well soon");
            balances.First(b => b.LeaveTypeId == sick.Id).Consume(1);
            db.LeaveRequests.Add(approved);
        }

        await db.SaveChangesAsync();
    }

    private async Task CreateUserAsync(string email, string password, Employee employee, string role)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = employee.FullName
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Failed to seed user {Email}: {Errors}", email, string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(user, role);
        if (role != Roles.Employee)
            await userManager.AddToRoleAsync(user, Roles.Employee);

        employee.LinkUserAccount(user.Id);
        await db.SaveChangesAsync();
    }

    private static DateOnly NextWeekday(DateOnly from, DayOfWeek day)
    {
        while (from.DayOfWeek != day)
            from = from.AddDays(1);
        return from;
    }
}
