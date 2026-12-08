using Hrms.Application.Common.Exceptions;
using Hrms.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Web.Infrastructure;

/// <summary>
/// Converts application exceptions thrown from /api endpoints into RFC 7807 ProblemDetails.
/// Non-API requests fall through to the MVC error page.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        // The middleware has already rewritten Request.Path to the error page; use the original path.
        var originalPath = httpContext.Features.Get<IExceptionHandlerFeature>()?.Path ?? httpContext.Request.Path.Value;
        if (originalPath is null || !originalPath.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
            return false;

        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ForbiddenAccessException => (StatusCodes.Status403Forbidden, "Forbidden"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Path}", originalPath);
        else
            logger.LogInformation("Request to {Path} failed with {Status}: {Message}", originalPath, status, exception.Message);

        var details = exception is ValidationException ve
            ? new ValidationProblemDetails(ve.Errors.ToDictionary(k => k.Key, v => v.Value)) { Title = title, Status = status }
            : new ProblemDetails
            {
                Title = title,
                Status = status,
                Detail = status == StatusCodes.Status500InternalServerError ? null : exception.Message
            };

        details.Extensions["traceId"] = httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(details, details.GetType(), options: null,
            contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
