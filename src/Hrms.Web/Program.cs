using Hrms.Application;
using Hrms.Application.Common.Interfaces;
using Hrms.Application.Common.Security;
using Hrms.Infrastructure;
using Hrms.Infrastructure.Persistence;
using Hrms.Web.Infrastructure;
using Hrms.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // ---- Layers ------------------------------------------------------------
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

    // ---- Security ----------------------------------------------------------
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "Hrms.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // API callers get status codes, not login-page redirects.
        options.Events.OnRedirectToLogin = ctx => ApiAwareRedirect(ctx.HttpContext, ctx.RedirectUri, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = ctx => ApiAwareRedirect(ctx.HttpContext, ctx.RedirectUri, StatusCodes.Status403Forbidden);
    });

    builder.Services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
        .AddPolicy(Policies.ManageEmployees, p => p.RequireRole(Roles.Admin, Roles.HRManager))
        .AddPolicy(Policies.ApproveLeave, p => p.RequireRole(Roles.Admin, Roles.HRManager, Roles.Manager));

    // ---- Web ---------------------------------------------------------------
    builder.Services.AddControllersWithViews();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Enterprise HRMS API",
            Version = "v1",
            Description = "Employee Management and Leave Management endpoints. Sign in through the web UI first; the API uses the same auth cookie."
        });
    });

    var app = builder.Build();

    // ---- Database ----------------------------------------------------------
    using (var scope = app.Services.CreateScope())
    {
        var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();
        if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
            await initializer.InitialiseAsync();
        if (app.Configuration.GetValue("Database:SeedDemoData", true))
            await initializer.SeedAsync();
    }

    // ---- Pipeline ----------------------------------------------------------
    app.UseExceptionHandler("/Home/Error");
    if (!app.Environment.IsDevelopment())
        app.UseHsts();

    // Friendly status pages for the UI only; API clients keep their raw status codes / ProblemDetails.
    app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api"),
        branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}"));
    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.DocumentTitle = "Enterprise HRMS API");
    }

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health").AllowAnonymous();
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}

static Task ApiAwareRedirect(HttpContext context, string redirectUri, int apiStatusCode)
{
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.StatusCode = apiStatusCode;
    else
        context.Response.Redirect(redirectUri);
    return Task.CompletedTask;
}

/// <summary>Exposed for WebApplicationFactory-based integration tests.</summary>
public partial class Program;
