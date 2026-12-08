using Hrms.Application.Common.Exceptions;
using Hrms.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Web.Controllers;

/// <summary>Base for all MVC controllers: CSRF protection, exception mapping, flash messages.</summary>
[AutoValidateAntiforgeryToken]
[MvcExceptionFilter]
[ApiExplorerSettings(IgnoreApi = true)] // UI controllers are not part of the public API surface
public abstract class AppController : Controller
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    protected void AddErrors(ValidationException ex)
    {
        foreach (var (key, messages) in ex.Errors)
            foreach (var message in messages)
                ModelState.AddModelError(key, message);
    }

    protected void FlashSuccess(string message) => TempData["Success"] = message;
    protected void FlashError(string message) => TempData["Error"] = message;
}
