---
name: ef-migration
description: Create, review, apply or roll back an EF Core migration for the HRMS database. Use after any change to entities, DbSets or entity configurations.
---

# EF Core migrations

The `dotnet-ef` tool is pinned in `dotnet-tools.json` (8.0.x). Always restore it first.

```bash
dotnet tool restore
```

> Only the .NET 10 runtime installed? Set `DOTNET_ROLL_FORWARD=Major` for the shell first, or `dotnet ef` won't start.

## Create
```bash
dotnet ef migrations add <PascalCaseName> \
  --project src/Hrms.Infrastructure \
  --startup-project src/Hrms.Web \
  --output-dir Persistence/Migrations
```
Name it after the change: `AddAttendanceTables`, `AddHalfDayToLeaveRequest` — not `Update1`.

## Review before committing
Open the generated `<timestamp>_<Name>.cs` and check:
- [ ] Tables land in schema `hr` (business) or `identity` (Identity) — never `dbo`.
- [ ] No unexpected `DropColumn` / `DropTable` (renames show up as drop + add — fix with `RenameColumn` by hand).
- [ ] Enums are `nvarchar(20)`, day values `decimal(5,1)`.
- [ ] New non-nullable columns on existing tables have a `defaultValue`.
- [ ] FKs to `Employees` are `Restrict` unless the data is owned by the employee.
- [ ] The `ApplicationDbContextModelSnapshot.cs` changed too.

## Apply
- Local / dev: just run the app — `Database:ApplyMigrationsOnStartup=true` calls `MigrateAsync()`.
- Manually: `dotnet ef database update --project src/Hrms.Infrastructure --startup-project src/Hrms.Web`
- Production: generate an idempotent script for the DBA instead of migrating on startup:
  ```bash
  dotnet ef migrations script --idempotent -o artifacts/migrate.sql --project src/Hrms.Infrastructure --startup-project src/Hrms.Web
  ```

## Undo
- Not pushed yet: `dotnet ef migrations remove ...` (same --project/--startup-project).
- Already pushed/shared: never edit or delete it — add a new migration that reverses the change.

## Remember
The InMemory provider (demo mode + tests) ignores migrations and uses `EnsureCreated`. A migration that "works" in tests can still fail on SQL Server — run once against LocalDB or `docker compose up` before pushing.
