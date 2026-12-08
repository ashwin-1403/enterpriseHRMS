using Hrms.Application.Common.Exceptions;
using Hrms.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Hrms.Web.Infrastructure;

/// <summary>Maps application exceptions in MVC actions to friendly pages / flash messages.</summary>
public sealed class MvcExceptionFilterAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case NotFoundException:
                context.Result = new NotFoundResult();
                context.ExceptionHandled = true;
                break;

            case ForbiddenAccessException:
                context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                context.ExceptionHandled = true;
                break;

            case DomainException or ValidationException:
                var tempData = context.HttpContext.RequestServices
                    .GetRequiredService<ITempDataDictionaryFactory>()
                    .GetTempData(context.HttpContext);
                tempData["Error"] = context.Exception is ValidationException ve
                    ? string.Join(" ", ve.Errors.SelectMany(e => e.Value))
                    : context.Exception.Message;

                var referer = context.HttpContext.Request.Headers.Referer.ToString();
                context.Result = Uri.TryCreate(referer, UriKind.Absolute, out var uri) &&
                                 uri.Host == context.HttpContext.Request.Host.Host
                    ? new RedirectResult(uri.PathAndQuery)
                    : new RedirectToActionResult("Index", "Home", null);
                context.ExceptionHandled = true;
                break;
        }
    }
}
