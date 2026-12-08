# Enterprise HRMS

An enterprise **Human Resource Management System** built on **ASP.NET Core 8 (MVC + REST API)** with Clean Architecture, CQRS, Entity Framework Core 8 and SQL Server.

This repository holds a **review build** with **two complete modules** of the full product:

| # | Module | Status |
|---|--------|--------|
| 1 | **Employee Management**: directory, onboarding, profile maintenance, reporting lines, off-boarding | ✅ Included |
| 2 | **Leave Management**: leave types, balances, self-service application, manager/HR approval workflow | ✅ Included |
| 3–12 | Attendance, Payroll, Recruitment, Performance, Learning, Expenses, Assets, Helpdesk, Analytics, Administration | 🗺️ Roadmap (see docs) |

📄 **Documentation**
- [Project Overview](docs/PROJECT_OVERVIEW.md): the complete product vision, all modules, roadmap
- [Module Specification](docs/MODULE_SPECIFICATION.md): detailed functional spec of the two modules in this repo
- [Architecture](docs/ARCHITECTURE.md): solution structure, design decisions, cross-cutting concerns

---

## Tech stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 8, C# 12 (see the note on .NET 10 in the [Project Overview](docs/PROJECT_OVERVIEW.md#6-technology-stack)) |
| Web | ASP.NET Core MVC (Razor views, Bootstrap 5) + REST API (Swagger / OpenAPI) |
| Application | MediatR 12 (CQRS), FluentValidation 11 |
| Data | Entity Framework Core 8, SQL Server (in-memory provider for demos and tests) |
| Security | ASP.NET Core Identity, cookie auth, role and policy authorization, antiforgery, lockout |
| Observability | Serilog (console + rolling file), health checks (`/health`) |
| Quality | xUnit (46 tests), GitHub Actions CI, central package management, `.editorconfig` |
| Delivery | Dockerfile + docker-compose (app + SQL Server 2022) |

## Getting started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer)
- One of the following:
  - **Nothing else.** Use the in-memory demo mode.
  - SQL Server / SQL Server LocalDB (installed with Visual Studio)
  - Docker Desktop

### Option A: Quick demo (no database needed)
```bash
dotnet run --project src/Hrms.Web --launch-profile "Hrms.Web (In-Memory demo)"
```
Open https://localhost:7180. Demo data is re-seeded every time the app starts.

### Option B: SQL Server / LocalDB
1. Check `ConnectionStrings:DefaultConnection` in `src/Hrms.Web/appsettings.json` (the default is LocalDB).
2. Run:
   ```bash
   dotnet run --project src/Hrms.Web
   ```
   Migrations are applied and demo data is seeded on first start. You can turn this off with `Database:ApplyMigrationsOnStartup` and `Database:SeedDemoData`.

### Option C: Docker
```bash
docker compose up --build
```
Open http://localhost:8080. Swagger is at http://localhost:8080/swagger.

### Visual Studio
Open `EnterpriseHRMS.sln`, set **Hrms.Web** as the startup project and press F5. Pick a launch profile from the run drop-down.

## Demo accounts

| Role | Email | Password | What to try |
|------|-------|----------|-------------|
| Admin | `admin@hrms.local` | `Admin@123` | Everything |
| HR Manager | `hr@hrms.local` | `Hr@12345` | Onboard, edit or deactivate employees; approve any leave |
| Line Manager | `manager@hrms.local` | `Manager@123` | Approve or reject leave for direct reports (Engineering team) |
| Employee | `employee@hrms.local` | `Employee@123` | Apply for and cancel leave; view balances and the directory |

> The login page has one-click buttons that fill in these accounts.

**Suggested walkthrough:** sign in as *Employee* and apply for leave → sign in as *Line Manager* and approve it in **Approvals** → sign in as *Employee* again and see the updated balance. Then sign in as *HR Manager* and onboard a new hire: the employee code and pro-rated leave balances are generated for you.

## API

Swagger UI is available at `/swagger` in Development, or when `Swagger:Enabled=true`. The API uses the same auth cookie as the UI, so sign in through the browser first.

| Method | Endpoint | Access |
|--------|----------|--------|
| GET | `/api/v1/employees?search=&departmentId=&status=&page=&pageSize=` | Signed-in users |
| GET | `/api/v1/employees/{id}` | Signed-in users |
| POST | `/api/v1/employees` | Admin, HR |
| PUT | `/api/v1/employees/{id}` | Admin, HR |
| POST | `/api/v1/employees/{id}/deactivate` | Admin, HR |
| GET | `/api/v1/leave/types` | Signed-in users |
| GET | `/api/v1/leave/balances?employeeId=&year=` | Self; manager or HR for others |
| GET | `/api/v1/leave/requests/mine` | Signed-in users |
| POST | `/api/v1/leave/requests` | Signed-in users |
| POST | `/api/v1/leave/requests/{id}/cancel` | Request owner |
| GET | `/api/v1/leave/approvals` | Manager, HR, Admin |
| POST | `/api/v1/leave/requests/{id}/approve` | Reporting manager, HR, Admin |
| POST | `/api/v1/leave/requests/{id}/reject` | Reporting manager, HR, Admin |

Errors are returned as RFC 7807 `application/problem+json`: `400` validation, `403` forbidden, `404` not found, `422` business rule violated.

## Running tests
```bash
dotnet test
```
The 46 tests cover domain rules (leave state machine, balances, working-day and pro-rata calculations) and full MediatR pipeline tests (validators + handlers + EF Core) for both modules.

## Project structure
```
EnterpriseHRMS/
├── src/
│   ├── Hrms.Domain/          Entities, enums, domain services. No dependencies.
│   ├── Hrms.Application/     CQRS commands/queries, validators, DTOs, interfaces
│   ├── Hrms.Infrastructure/  EF Core DbContext, migrations, Identity, seeding
│   └── Hrms.Web/             MVC controllers & views, REST API, startup
├── tests/
│   └── Hrms.UnitTests/       Domain + application tests
├── docs/                     Project & module documentation
├── Directory.Build.props     Shared build settings (net8.0, nullable, C# 12)
├── Directory.Packages.props  Central NuGet version management
├── Dockerfile / docker-compose.yml
└── .github/workflows/ci.yml  Build + test + container build
```

## Database migrations
```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/Hrms.Infrastructure --startup-project src/Hrms.Web --output-dir Persistence/Migrations
dotnet ef database update --project src/Hrms.Infrastructure --startup-project src/Hrms.Web
```
