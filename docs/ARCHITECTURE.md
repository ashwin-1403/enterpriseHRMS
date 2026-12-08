# Architecture

## 1. Clean Architecture

The solution uses **Clean Architecture**. Dependencies point inwards only, so business rules do not depend on the database, the UI or any framework.

```mermaid
flowchart TB
    Web["<b>Hrms.Web</b><br/>MVC controllers · Razor views · REST API<br/>auth · exception handling · startup"]
    Infra["<b>Hrms.Infrastructure</b><br/>EF Core DbContext · migrations · Identity<br/>audit interceptor · seeding"]
    App["<b>Hrms.Application</b><br/>CQRS commands & queries · validators<br/>DTOs · pipeline behaviours · interfaces"]
    Domain["<b>Hrms.Domain</b><br/>Entities · enums · domain services<br/>business invariants"]

    Web --> App
    Web --> Infra
    Infra --> App
    App --> Domain
```

| Project | Responsibility | Depends on |
|---|---|---|
| `Hrms.Domain` | Entities with behaviour (`LeaveRequest.Approve()`, `LeaveBalance.Consume()`, `Employee.Deactivate()`), domain services (`WorkingDayCalculator`, `LeavePolicy`), `DomainException` | nothing |
| `Hrms.Application` | One class per use case (command/query + validator + handler), DTOs, `IApplicationDbContext`, `ICurrentUserService`, `IDateTimeProvider` | Domain |
| `Hrms.Infrastructure` | `ApplicationDbContext`, entity configurations, migrations, `AuditableEntityInterceptor`, ASP.NET Identity, `DbInitializer` | Application |
| `Hrms.Web` | MVC + API controllers, views, `CurrentUserService`, exception handling, composition root (`Program.cs`) | Application, Infrastructure |

## 2. Request flow (CQRS with MediatR)

```mermaid
sequenceDiagram
    actor U as User
    participant C as Controller (MVC / API)
    participant M as MediatR
    participant P as PerformanceBehavior
    participant V as ValidationBehavior
    participant H as Handler
    participant D as Domain entity
    participant DB as DbContext + AuditInterceptor

    U->>C: POST /Leave/Apply
    C->>M: Send(ApplyLeaveCommand)
    M->>P: start timer
    P->>V: run FluentValidation validators
    V-->>C: ValidationException (400 / form errors)
    V->>H: Handle()
    H->>DB: load employee, balance, holidays
    H->>D: new LeaveRequest(...) / balance.Consume()
    D-->>H: DomainException if a rule is broken (422)
    H->>DB: SaveChangesAsync() — audit fields stamped
    H-->>C: result
    C-->>U: redirect + success message
```

Controllers are thin. They translate HTTP into a command or query and send it. Every use case lives in **one file** under `Application/Features/<Module>/` (vertical slice), so a reviewer can read a feature from top to bottom in one place.

## 3. Where business rules live

| Rule type | Location | Example |
|---|---|---|
| Input shape | FluentValidation validator | Email format, required fields, start date not in the past |
| Rules that need data | Validator (async) or handler | Unique email, department exists, overlap check, available balance |
| Invariants of one entity | Domain entity method | Only *Pending* can be approved; nobody reviews their own request; balance cannot go negative |
| Rules spanning entities | Handler | Approval deducts the balance in the same transaction; deactivation withdraws pending leave |
| Authorisation | Policy on controller **and** data check in handler | `ApproveLeave` policy + "is this the reporting manager?" |

Entity setters are `private`, so an entity cannot be put into an invalid state from outside.

## 4. Cross-cutting concerns

| Concern | Implementation |
|---|---|
| **Validation** | `ValidationBehavior<,>` runs all validators for a request before the handler |
| **Performance logging** | `PerformanceBehavior<,>` logs every request and warns when one takes more than 500 ms |
| **Auditing** | `AuditableEntityInterceptor` stamps `CreatedAtUtc/By` and `ModifiedAtUtc/By` on every save |
| **Soft delete** | The interceptor turns `Delete` into `IsDeleted = true`; a global EF query filter hides deleted rows |
| **Error handling (API)** | `GlobalExceptionHandler` (`IExceptionHandler`) maps exceptions to RFC 7807 ProblemDetails: 400 / 403 / 404 / 422 / 500 |
| **Error handling (UI)** | `MvcExceptionFilter` shows a flash message or redirects to Not Found / Access Denied; friendly status-code pages |
| **Authentication** | ASP.NET Core Identity with cookies; API calls get 401/403 instead of a redirect |
| **Authorisation** | Fallback policy (sign-in required everywhere), named policies `ManageEmployees` and `ApproveLeave`, data-level checks in handlers |
| **CSRF** | `[AutoValidateAntiforgeryToken]` on all MVC controllers |
| **Logging** | Serilog, configured in `appsettings.json` (console + daily rolling file); request logging middleware |
| **Health** | `/health` endpoint with a database connectivity check |
| **Time** | `IDateTimeProvider`, so tests can fix "today" |
| **Configuration** | `Database:Provider` (SqlServer / InMemory), `ApplyMigrationsOnStartup`, `SeedDemoData`, `Swagger:Enabled` |

## 5. Persistence

- **EF Core 8 code-first** with migrations in `Infrastructure/Persistence/Migrations`.
- Schemas: `hr` for business tables and `identity` for login tables.
- Enums are stored as readable strings. Money and day values use `decimal(5,1)`.
- Unique indexes: employee code, email, linked user, leave balance (employee + type + year), holiday date.
- `EnableRetryOnFailure` for transient SQL errors (Azure SQL ready).
- Reads use `AsNoTracking()` and project straight to DTOs.

## 6. Testing strategy

| Level | What | Tooling |
|---|---|---|
| Domain unit tests | Entity state machines, calculators, policies | xUnit |
| Application tests | The **real MediatR pipeline** (validators + behaviours + handlers) against an isolated in-memory database per test, with a fake clock and fake signed-in user | xUnit, EF Core InMemory |
| HTTP smoke tests | Run manually during development (login, role access, apply → approve → balance, API status codes) | curl |
| *Planned* | Integration tests with `WebApplicationFactory` + SQL Server Testcontainers; UI tests with Playwright | — |

## 7. Deployment

```mermaid
flowchart LR
    Dev["Developer push / PR"] --> CI["GitHub Actions<br/>restore · build · test · coverage"]
    CI --> IMG["Docker image"]
    IMG --> ENV1["Azure App Service / AKS<br/>or IIS on-prem"]
    ENV1 --> SQL[("Azure SQL / SQL Server")]
    ENV1 --> LOG["Logs → Seq / App Insights"]
```

- **Local**: `dotnet run`, or `docker compose up` (app + SQL Server 2022).
- **Secrets**: User Secrets in development; environment variables or Azure Key Vault in higher environments. No secrets are committed. The compose file contains a local-only demo password.

## 8. Extending the system (adding a module)

1. Add entities to `Hrms.Domain/Entities` and put their rules in entity methods.
2. Add `DbSet`s to `IApplicationDbContext` and `ApplicationDbContext`, plus an `IEntityTypeConfiguration`.
3. Create `Hrms.Application/Features/<Module>/` with one command/query + validator + handler per use case.
4. Add an MVC controller and views, and an `[ApiController]` under `Controllers/Api`.
5. Add a migration: `dotnet ef migrations add <Name> ...`.
6. Add tests in `Hrms.UnitTests`.

No existing module needs to change. That is what makes the 12-module roadmap safe to deliver step by step.
