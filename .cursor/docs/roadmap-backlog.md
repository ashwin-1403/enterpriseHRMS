# Backlog — next work and open questions

Client-facing roadmap: `docs/PROJECT_OVERVIEW.md` §8. This is the engineering view.

## Phase 1.1 (next)
| # | Item | Notes / design hint |
|---|---|---|
| 1 | Email + in-app notifications on apply / approve / reject | MediatR notifications raised from handlers; `INotificationService` in Application, SMTP/SendGrid in Infrastructure; send after `SaveChangesAsync` (outbox if reliability needed) |
| 2 | Half-day leave | `ApplyLeaveCommand.HalfDay` (First/Second half) → `TotalDays = 0.5`; types already `decimal`; only valid for single-day requests |
| 3 | Team leave calendar | Query approved leave for my direct reports in a month; render as a simple grid, no JS calendar lib needed |
| 4 | Admin screens: leave types, holidays | CRUD via the same slice pattern; Admin policy |
| 5 | Year-end processing: next-year balances + carry-forward | Background job (hosted service or Hangfire); `LeaveType.MaxCarryForward`; idempotent per year |
| 6 | Create login from onboarding screen | `IIdentityService` in Application, implemented with `UserManager`; email a set-password link |
| 7 | Excel import/export of employees | ClosedXML (MIT); validate every row with the existing validator, report row errors |
| 8 | Integration tests | `WebApplicationFactory<Program>` (already `public partial class Program`) + Testcontainers SQL Server |
| 9 | Retarget to .NET 10 LTS | See ADR-011 |

## Open questions for the client
- Sandwich rule: should weekends/holidays between leave days count?
- Leave year: calendar year (current) or financial year (Apr–Mar)?
- Multi-level approval (manager → HR) for long leave? Threshold?
- Probation: can employees on probation take EL?
- Weekend definition: Sat+Sun for everyone, or per location/shift?
- SSO provider: Entra ID / Google Workspace / none?
- Data residency and hosting: Azure India regions, on-prem IIS?

## Tech debt (known, accepted for Phase 1)
- API auth shares the UI cookie — needs JWT/OIDC for mobile/integrations.
- `GetEmployeesQuery` search uses `ToLower().Contains` — fine for thousands of rows; add full-text index beyond that.
- Holidays are company-wide; multi-location calendars need a `Location` dimension.
