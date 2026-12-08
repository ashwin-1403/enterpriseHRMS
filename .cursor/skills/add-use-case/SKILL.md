---
name: add-use-case
description: Add a new command or query (CQRS use case) to an existing HRMS module, end to end — validator, handler, MVC action/view, API endpoint and tests. Use when asked to add a feature, endpoint, screen or business action to Employee or Leave Management.
---

# Add a use case

Follow this order. Each step names a file that already does it — copy its shape.

## 1. Decide command vs query
- Changes data → **command** in `src/Hrms.Application/Features/<Module>/Commands/`.
- Reads data → **query** in `src/Hrms.Application/Features/<Module>/Queries/`.

## 2. Domain first (only if there's a new rule)
- Rule that only needs one entity's data → method on the entity that throws `DomainException`.
  Example: `LeaveRequest.Approve()` in `src/Hrms.Domain/Entities/LeaveRequest.cs`.
- Add a test in `tests/Hrms.UnitTests/Domain/`.

## 3. One file: request + validator + handler
Template: `Features/Leave/Commands/ApplyLeave.cs`.

```csharp
public sealed class DoThingCommand : IRequest<Guid>   // class with setters if bound from an MVC form
{
    public Guid Id { get; set; }
}

internal sealed class DoThingCommandValidator : AbstractValidator<DoThingCommand>
{
    public DoThingCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DoThingCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock)
    : IRequestHandler<DoThingCommand, Guid>
{
    public async Task<Guid> Handle(DoThingCommand request, CancellationToken ct)
    {
        var me = await db.GetCurrentEmployeeAsync(currentUser, ct);   // if the user matters
        // load → check permissions (ForbiddenAccessException) → call entity methods → one SaveChangesAsync
    }
}
```

Checklist:
- [ ] Validator is `internal sealed` (it is registered automatically — don't register by hand).
- [ ] Data-level permission check in the handler, not only on the controller.
- [ ] Queries: `AsNoTracking()` + `Select` into a DTO record.
- [ ] Use `clock.Today` / `clock.UtcNow`, never `DateTime.Now`.

## 4. Web
- MVC: action in `Controllers/<Module>Controller.cs`. POST pattern (copy `LeaveController.Apply`):
  try `Mediator.Send` → `FlashSuccess` + redirect; catch `ValidationException` → `AddErrors`; catch `DomainException` → `ModelState.AddModelError`; re-render.
- Restricted? add `[Authorize(Policy = Policies.X)]`. New policy → `Application/Common/Security/Roles.cs` + `Program.cs`.
- View in `Views/<Module>/`. Locals for ViewData casts (see `aspnet.mdc`).
- API: action in `Controllers/Api/<Module>ApiController.cs`, no try/catch.

## 5. Tests
Add to `tests/Hrms.UnitTests/Application/<Module>...Tests.cs` using `TestHarness`:
happy path, each validator rule, each `DomainException`, and the forbidden case.

## 6. Docs
- New business rule → add an ID row to `docs/MODULE_SPECIFICATION.md` (EM-R* / LM-R*).
- New endpoint → API tables in `README.md` and `MODULE_SPECIFICATION.md`.

## 7. Verify
`dotnet build` (0 warnings) and `dotnet test`. Then use the `verify-app` skill for anything with UI.
