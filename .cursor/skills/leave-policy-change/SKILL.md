---
name: leave-policy-change
description: Change or add HR leave policy — leave types, annual entitlement, max consecutive days, pro-rata formula, holidays, approval rules. Use when the client asks for a policy difference (e.g. "casual leave should be 10 days", "add maternity leave", "approvals need two levels").
---

# Change leave policy

Policy is spread over a few precise places. Find the right one before editing.

| Policy | Where it lives | Notes |
|---|---|---|
| Leave types, annual days, paid/unpaid, max per request | `DbInitializer.SeedAsync` (`new LeaveType(...)`) | Seed only runs on an empty DB. For an existing DB write a data migration or a one-off SQL script — don't rely on reseeding. |
| Company holidays | `DbInitializer.SeedAsync` (`new Holiday(...)`) | Seeded for the current year only. Unique per date. |
| Pro-rata for joiners | `Domain/Services/LeavePolicy.ProRate` | Rule LM-R9. Covered by `LeavePolicyTests` — update the `InlineData`. |
| Working-day counting | `Domain/Services/WorkingDayCalculator` | Rule LM-R2. Weekend = Sat+Sun hard-coded; a 6-day week needs a config change, ask first. |
| Overlap, max days, balance check | `Features/Leave/Commands/ApplyLeave.cs` handler | Rules LM-R3/4/5. Order matters: cheap checks first, balance last. |
| Who can approve | `Features/Leave/Commands/ReviewLeave.cs` `LoadForReviewAsync` + `GetPendingApprovalsQuery` | Rule LM-R6. Change both, or the inbox and the permission will disagree. |
| State transitions | `Domain/Entities/LeaveRequest.cs` | Update the state diagram in the spec too. |
| Balance deduction/restore | `ReviewLeave.cs` (approve) and `CancelLeave.cs` | Must stay in the same `SaveChangesAsync` as the status change. |

## Procedure
1. Write down the new rule as a row in `docs/MODULE_SPECIFICATION.md` §2.5 (new ID or edit the existing one) and confirm wording with the user.
2. Write/adjust the failing test first (`LeaveWorkflowTests` or `LeavePolicyTests`).
3. Make the change in the place from the table.
4. If data on existing databases must change → `ef-migration` skill (data migration with `migrationBuilder.Sql`).
5. Update the §2.2 configuration table in the spec if types/days changed.
6. `dotnet test`, then `verify-app`.

## Known open policy questions
See `.cursor/docs/roadmap-backlog.md` (half-day leave, carry-forward, multi-level approval, sandwich rule).
