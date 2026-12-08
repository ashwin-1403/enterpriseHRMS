using System.Diagnostics;
using Hrms.Application.Features.Dashboard;
using Hrms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Web.Controllers;

public class HomeController : AppController
{
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await Mediator.Send(new GetDashboardQuery(), ct));

    // Error pages are re-executed with the original HTTP method, so they must accept any verb
    // and must not demand an antiforgery token.
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel(Activity.Current?.Id ?? HttpContext.TraceIdentifier, 500));

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [Route("Home/StatusCode/{code:int}")]
    public new IActionResult StatusCode(int code) =>
        View("Error", new ErrorViewModel(HttpContext.TraceIdentifier, code));
}
