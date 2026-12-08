# Enterprise HRMS: Project Overview

| | |
|---|---|
| **Document** | Project Overview & Product Roadmap |
| **Version** | 1.0 |
| **Platform** | ASP.NET Core 8 · SQL Server · Docker |
| **Repository scope** | Phase 1 review build: Employee Management + Leave Management |

---

## 1. Executive summary

**Enterprise HRMS** is a web-based Human Resource Management System for mid-size and large organisations (100–10,000 employees). It replaces spreadsheets, email approvals and disconnected tools with one system of record for the employee lifecycle, **from hire to retire**.

The full product has **12 functional modules**, delivered in phases. This repository contains the **first two modules, built to production standard**, so that the client can review:

- the architecture and code quality the whole product will follow,
- a working end-to-end business workflow (leave application → approval → balance update),
- security, validation, auditing, testing and deployment practices.

## 2. Business problem

| Pain point today | How Enterprise HRMS addresses it |
|---|---|
| Employee data scattered across spreadsheets and email | One employee master with an audit trail |
| Leave requested over email or chat; balances tracked by hand | Self-service leave with automatic balance calculation |
| Managers lack visibility of team availability | Approval inbox, team calendar and dashboards |
| Policy rules (pro-rata, max days, holidays) applied inconsistently | Rules enforced centrally in the domain layer |
| No audit trail for compliance | Every change stamped with who and when; soft delete only |
| Separate tools for payroll, attendance and hiring | Modular platform sharing one employee master |

## 3. Users & roles

| Role | Description | Key capabilities |
|---|---|---|
| **Admin** | System administrator | Configuration, users and roles, all HR capabilities |
| **HR Manager** | People-operations team | Employee lifecycle, policies, organisation-wide approvals, reports |
| **Line Manager** | Anyone with direct reports | Team approvals, team visibility |
| **Employee** | Every staff member | Self-service: profile, leave, attendance, payslips, claims |
| *Finance* (later phase) | Payroll and accounts | Payroll runs, reimbursements |
| *Recruiter* (later phase) | Talent acquisition | Job requisitions, candidates, offers |

Authorisation combines **roles** (what kind of user you are) with **data relationships** (e.g. a manager can approve leave only for their *own* direct reports).

## 4. Complete module map

```mermaid
flowchart LR
    subgraph P1["Phase 1 · In this repository"]
        EM["1. Employee Management"]
        LM["2. Leave Management"]
    end
    subgraph P2["Phase 2 · Workforce operations"]
        AT["3. Attendance & Time"]
        PR["4. Payroll & Compensation"]
    end
    subgraph P3["Phase 3 · Talent"]
        RC["5. Recruitment & Onboarding"]
        PM["6. Performance Management"]
        LD["7. Learning & Development"]
    end
    subgraph P4["Phase 4 · Services & insight"]
        EX["8. Expenses & Reimbursement"]
        AS["9. Asset Management"]
        HD["10. HR Helpdesk"]
        RA["11. Reports & Analytics"]
    end
    AD["12. Administration & Platform"]

    EM --> LM --> AT --> PR
    EM --> RC --> PM --> LD
    EM --> EX & AS & HD
    LM & AT & PR & PM --> RA
    AD -.-> P1 & P2 & P3 & P4
```

### Module catalogue

| # | Module | Key features | Phase |
|---|---|---|---|
| 1 | **Employee Management** ✅ | Employee master, departments, reporting hierarchy, onboarding with auto employee code, profile maintenance, status lifecycle (probation, notice, inactive), off-boarding, directory search | **1 (built)** |
| 2 | **Leave Management** ✅ | Leave types and policies, yearly entitlement with pro-rata, holiday calendar, self-service application, manager/HR approval, cancellation with balance restore, balance dashboard | **1 (built)** |
| 3 | Attendance & Time | Web/mobile check-in, shift rosters, biometric device integration, regularisation requests, overtime, timesheets | 2 |
| 4 | Payroll & Compensation | Salary structures, statutory deductions (PF, ESI, PT, TDS), payroll run, payslips, bank file export, full-and-final settlement | 2 |
| 5 | Recruitment & Onboarding | Job requisitions, careers page, candidate pipeline (ATS), interview scheduling, offer letters, digital onboarding checklist that creates the employee record | 3 |
| 6 | Performance Management | Goals/OKRs, appraisal cycles, self/manager/360° reviews, rating calibration, PIPs | 3 |
| 7 | Learning & Development | Course catalogue, training calendar, nominations, certifications, skill matrix | 3 |
| 8 | Expenses & Reimbursement | Claims with receipts, policy limits, multi-level approval, payroll integration | 4 |
| 9 | Asset Management | IT/physical asset register, allocation, return on exit, maintenance | 4 |
| 10 | HR Helpdesk | Ticketing for HR queries, SLAs, knowledge base, letters on request | 4 |
| 11 | Reports & Analytics | Headcount, attrition, leave utilisation, payroll cost, diversity dashboards, scheduled reports, Excel/PDF export | 4 |
| 12 | Administration & Platform | Org setup (entities, locations), RBAC, audit log viewer, email/in-app notifications, SSO (Azure AD / Entra ID), REST APIs and webhooks for integrations | All phases |

## 5. What this repository demonstrates

| Area | Demonstrated by |
|---|---|
| **Two complete business modules** | Employee Management and Leave Management, with UI and REST API |
| **End-to-end workflow** | Apply → manager approves → balance deducted → employee may cancel → balance restored |
| **Rich domain rules** | Working days exclude weekends and holidays; pro-rata entitlement; maximum consecutive days; overlap detection; pending days reserved against the balance; no self-approval; circular reporting lines prevented |
| **Security** | ASP.NET Core Identity, password policy, account lockout, role and policy authorisation, data-level authorisation, antiforgery tokens, secure cookies |
| **Enterprise architecture** | Clean Architecture, CQRS with MediatR, validation pipeline, global exception handling with ProblemDetails |
| **Compliance-ready data** | Automatic audit stamps (created/modified by and at), soft delete with global query filters |
| **Operability** | Structured logging (Serilog), health checks, Docker, CI pipeline |
| **Quality** | 46 automated tests; zero build warnings |

## 6. Technology stack

| Concern | Choice | Rationale |
|---|---|---|
| Framework | **.NET 8**, ASP.NET Core MVC | Built on .NET 8 as required. Microsoft support for .NET 8 ended on 10 Nov 2026, so production go-live should be on **.NET 10 LTS**. Upgrading is a one-line change (`TargetFramework` in `Directory.Build.props`) plus package version bumps, because the code uses no deprecated APIs |
| UI | Razor views + Bootstrap 5 | Server-rendered, accessible, no SPA build chain needed for an admin-style product. A React/Angular front end can use the same REST API later |
| API | ASP.NET Core Web API + Swagger | Integrations, mobile app, future SPA |
| Application | MediatR (CQRS), FluentValidation | Each use case is isolated and testable; validation runs in one pipeline |
| Data | EF Core 8 + SQL Server | Enterprise standard; migrations; Azure SQL ready |
| Identity | ASP.NET Core Identity | Can be extended to SSO with Entra ID / OpenID Connect |
| Logging | Serilog | Structured logs; can feed Seq, ELK or Application Insights |
| Hosting | Docker, IIS or Azure App Service | Runs on-premises or in the cloud |
| CI/CD | GitHub Actions | Build, test, coverage, container image |

## 7. Non-functional requirements (target for the full product)

| Category | Target |
|---|---|
| Performance | < 500 ms p95 for interactive pages at 1,000 concurrent users. Requests slower than this are logged automatically by the pipeline |
| Scalability | Stateless web tier, so it scales horizontally behind a load balancer |
| Availability | 99.9% (Azure App Service + Azure SQL with geo-replication) |
| Security | OWASP Top 10 mitigations, encryption in transit (TLS) and at rest (TDE), RBAC, audit trail, lockout |
| Privacy | Personal data minimisation, role-restricted visibility of balances and personal data, export/erasure support (GDPR / DPDP Act) |
| Maintainability | Clean Architecture, automated tests, CI quality gates, coding conventions in `.editorconfig` |
| Accessibility | WCAG 2.1 AA for UI screens |

## 8. Delivery roadmap

| Phase | Scope | Indicative duration |
|---|---|---|
| **Phase 1** ✅ | Platform foundation, Employee Management, Leave Management | *This review build* |
| Phase 1.1 | Notifications (email + in-app), team leave calendar, half-day leave, carry-forward and encashment rules, Excel import/export of employees, login provisioning from the employee screen | 3–4 weeks |
| Phase 2 | Attendance & Time, Payroll | 10–12 weeks |
| Phase 3 | Recruitment & Onboarding, Performance, Learning | 10–12 weeks |
| Phase 4 | Expenses, Assets, Helpdesk, Reports & Analytics | 8–10 weeks |
| Ongoing | SSO, mobile app (on the same REST API), integrations | Parallel track |

*Durations are estimates and will be refined with the client during requirement workshops.*

## 9. Review checklist for the client

1. Run the app (see [README](../README.md); the in-memory demo needs no database).
2. Walk through the leave workflow with the four demo accounts.
3. Review the [Module Specification](MODULE_SPECIFICATION.md) against your HR policies, and flag rules that differ (e.g. leave types, pro-rata method, approval levels).
4. Review the [Architecture](ARCHITECTURE.md) and the code for standards and fit with your IT landscape.
5. Confirm the priority order of Phase 2–4 modules.
