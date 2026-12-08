# Gotchas — things that already bit us

### Validators silently not running
`AddValidatorsFromAssembly` skips `internal` classes by default, and all our validators are internal.
Fixed with `includeInternalTypes: true` in `Application/DependencyInjection.cs`. If validation "does nothing", check this first.

### API errors turning into 400 / HTML error pages
Two causes, both fixed — don't reintroduce:
1. `UseStatusCodePagesWithReExecute` re-ran API 403/422 responses through `/Home/StatusCode` **as a POST**, where the antiforgery filter returned 400. Status pages are now only for non-`/api` paths (`app.UseWhen` in `Program.cs`), and error actions have `[IgnoreAntiforgeryToken]`.
2. `ExceptionHandlerMiddleware` rewrites `Request.Path` to `/Home/Error` **before** calling `IExceptionHandler`s. `GlobalExceptionHandler` must read the original path from `IExceptionHandlerFeature.Path`.

### Swagger 500: "Ambiguous HTTP method for action"
Attribute-routed MVC actions without `[HttpGet]` (e.g. `HomeController.StatusCode`) get picked up by ApiExplorer. `AppController` has `[ApiExplorerSettings(IgnoreApi = true)]` — keep MVC controllers inheriting it.

### Razor: quotes inside tag-helper attributes
`asp-items="(IEnumerable<SelectListItem>)ViewData["Managers"]!"` fails with CS1003. Assign to a local in `@{ }` and use `asp-items="managers"`.

### Date inputs showing empty
`DateOnly` renders as `12/7/2026` by default, which `<input type="date">` ignores. Always add `asp-format="{0:yyyy-MM-dd}"`.

### Only .NET 10 installed locally
The projects target net8.0. The SDK builds fine, but running tests / `dotnet ef` needs the 8.0 runtime. Workaround: `DOTNET_ROLL_FORWARD=Major`. CI uses the real .NET 8 SDK.

### Seed data depends on "today"
`DbInitializer` creates a pending leave next week and a past approved one in January of the current year, plus holidays for the current year only. Screens look different depending on the date you run them; balances for next year don't exist until a year-end job is built.

### Test dates
`FakeClock` is Monday 7 Dec 2026 and `TestHarness` seeds 2026 balances only. A test whose leave spans into 2027 fails with "No entitlement" instead of the error you're testing.

### Locked DLL on rebuild
A running `Hrms.Web` process locks the build output. Stop it before `dotnet build`.
