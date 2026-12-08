---
name: add-module
description: Scaffold a new HRMS module from the roadmap (Attendance, Payroll, Recruitment, Performance, Expenses, Assets, Helpdesk...) following the same Clean Architecture slices as Employee and Leave Management. Use only when explicitly asked to start a new module.
---

# Add a new module

Read `docs/PROJECT_OVERVIEW.md` §4 for the module's agreed scope and `.cursor/docs/roadmap-backlog.md` for open decisions first. Ask before inventing scope.

## Steps

1. **Domain** — `src/Hrms.Domain/Entities/<Entity>.cs`
   - Inherit `AuditableEntity`, private setters, private EF ctor, behaviour methods.
   - New enums go in `src/Hrms.Domain/Enums/Enums.cs`.
   - Link to people through `EmployeeId` (the employee master is the hub; never duplicate employee data).

2. **Persistence**
   - Add `DbSet<T>` to `IApplicationDbContext` **and** `ApplicationDbContext`.
   - Add `IEntityTypeConfiguration<T>` in `Infrastructure/Persistence/Configurations/` (table name, lengths, precision, enums as strings, unique indexes, `DeleteBehavior.Restrict` to Employee unless child data).
   - Run the `ef-migration` skill.
   - Reference/demo data → `DbInitializer.SeedAsync` (keep it idempotent).

3. **Application** — `src/Hrms.Application/Features/<Module>/`
   - `<Module>Dtos.cs`, then one file per use case (see `add-use-case` skill).

4. **Security**
   - New roles/policies in `Application/Common/Security/Roles.cs`, wire in `Program.cs` `AddAuthorizationBuilder()`.
   - Update the security matrix in `docs/MODULE_SPECIFICATION.md`.

5. **Web**
   - `Controllers/<Module>Controller.cs : AppController`, views in `Views/<Module>/`.
   - `Controllers/Api/<Module>ApiController.cs` with route `api/v1/<module>`.
   - Sidebar: move the item out of "Coming soon" in `Views/Shared/_Layout.cshtml`.
   - Dashboard tiles, if any → `Features/Dashboard/GetDashboard.cs`.

6. **Tests** — domain tests + `TestHarness` pipeline tests. Extend `TestHarness.Seed()` if the module needs reference data.

7. **Docs**
   - `docs/MODULE_SPECIFICATION.md`: new section (purpose, features table with IDs, rules, screens, API).
   - `docs/PROJECT_OVERVIEW.md`: mark the module ✅ in the catalogue and roadmap.
   - `README.md`: module table, API table, test count.
   - `.cursor/docs/decisions.md`: add an ADR for any non-obvious choice.

## Done when
Build has 0 warnings, all tests pass, the in-memory demo runs and the new screens work for each role (`verify-app` skill).
