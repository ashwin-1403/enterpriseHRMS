# Architecture decision log

Short ADRs. Add a new one at the bottom; don't rewrite old ones — supersede them.

---

### ADR-001 — Clean Architecture with four projects
**Decision:** Domain / Application / Infrastructure / Web.
**Why:** 12-module roadmap; business rules must be testable without a database or web server, and modules must be addable without touching others.
**Trade-off:** more projects and indirection than a single-project MVC app.

### ADR-002 — CQRS with MediatR 12, vertical slices
**Decision:** One file per use case (request + validator + handler) under `Features/<Module>/`.
**Why:** a reviewer can read a feature top-to-bottom; validation/logging applied once via pipeline behaviours.
**Constraint:** stay on MediatR 12.x — 13+ requires a commercial licence.

### ADR-003 — No repository layer; `IApplicationDbContext` exposes `DbSet`s
**Why:** EF Core already is a unit of work + repository. A generic repository would hide `Include`/projection and add code without value.
**Trade-off:** Application references `Microsoft.EntityFrameworkCore` (for `DbSet`, `ToListAsync`). Accepted.

### ADR-004 — Rich domain entities with private setters
**Why:** invariants (leave state machine, balance never negative, no self-review) can't be bypassed by a handler.
**Consequence:** EF needs private parameterless ctors; MVC forms bind to commands, never to entities.

### ADR-005 — Exceptions for business failures (not a Result type)
**Decision:** `DomainException`, `ValidationException`, `NotFoundException`, `ForbiddenAccessException`, mapped centrally (ProblemDetails for API, ModelState/flash for MVC).
**Why:** less ceremony in handlers; one mapping place. Revisit if hot paths show exception cost.

### ADR-006 — Server-rendered MVC + REST API (no SPA)
**Why:** admin-style product, fast to review, no JS build chain. The API exists for integrations, a future mobile app or SPA.
**Note:** API uses the same auth cookie for now; JWT/OIDC planned with SSO (Phase 1.1+).

### ADR-007 — Approval authority = role OR data relationship
**Decision:** Admin/HR can review anything; otherwise only the applicant's direct `ManagerId`. Role `Manager` only controls *menu access*.
**Why:** managers change often; tying approvals to roles alone would let any manager approve anyone.

### ADR-008 — Pending leave reserves balance
**Decision:** Available = Allocated − Used − Pending.
**Why:** otherwise an employee can submit several requests that each fit the balance but together exceed it.

### ADR-009 — Soft delete + audit via EF interceptor
**Why:** HR data has legal retention needs; nothing should disappear without trace. Doing it in an interceptor means handlers can't forget.

### ADR-010 — InMemory provider for demo mode and tests
**Why:** client reviewers can run the app with zero setup; tests are fast and isolated.
**Risk:** InMemory doesn't enforce relational constraints or SQL translation. Mitigation: run against SQL Server before release; Testcontainers integration tests planned.

### ADR-011 — .NET 8 target
**Decision:** net8.0 because the client asked for it.
**Note:** .NET 8 support ended 10 Nov 2026. Recommend retargeting to .NET 10 LTS before go-live — change `TargetFramework` in `Directory.Build.props`, bump the 8.0.x packages to 10.0.x, re-run tests and regenerate nothing else.
