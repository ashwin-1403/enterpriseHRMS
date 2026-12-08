---
name: code-review
description: Review a diff or pull request in the HRMS repo against this project's architecture, security and quality bar. Use when asked to review changes, a branch or a PR before it goes to the client.
---

# Review checklist

Report findings as: **file:line — problem — why it matters — suggested fix**. Most severe first. Don't pad with style nits the `.editorconfig` already handles.

## Architecture
- [ ] Domain has no new package references; Application doesn't reference Infrastructure or Web.
- [ ] Business rules are in entities/handlers, not controllers or views.
- [ ] New use cases follow the one-file slice (request + validator + handler).
- [ ] No `DateTime.Now` / `HttpContext` outside Web — `IDateTimeProvider` / `ICurrentUserService`.
- [ ] No new package versions outside `Directory.Packages.props`; no commercial-licence upgrades (MediatR 13+, AutoMapper 15+, FluentAssertions 8+).

## Correctness
- [ ] Every new rule has a test, and the test fails without the change.
- [ ] Multi-entity changes are saved in one `SaveChangesAsync`.
- [ ] Queries that EF can't translate (client-side evaluation, custom methods in `Where`) — would throw on SQL Server even if InMemory passes.
- [ ] Date edge cases: weekends, holidays, year boundary, same-day ranges.
- [ ] Migration reviewed (see `ef-migration` skill).

## Security (HR data)
- [ ] Every new MVC/API action is covered by the fallback policy or an explicit policy; `[AllowAnonymous]` justified.
- [ ] Data-level permission check in the handler for anything about *another* employee.
- [ ] Forms post with antiforgery (tag-helper `<form method="post">`).
- [ ] No personal data or secrets in logs, exceptions sent to clients, or committed config.
- [ ] Razor: no `Html.Raw` on user input.

## UX / API contract
- [ ] POST-redirect-GET, flash messages on success, field errors on validation failure.
- [ ] API returns ProblemDetails with the right status (400/403/404/422), DTOs not entities.
- [ ] Buttons hidden for roles that can't use them.

## Docs
- [ ] `docs/MODULE_SPECIFICATION.md` rules/API tables and README updated; test count current.
