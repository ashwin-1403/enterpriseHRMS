using System.Diagnostics;
using Hrms.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Hrms.Application.Common.Behaviors;

/// <summary>Logs every request and warns about slow ones.</summary>
public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
    ICurrentUserService currentUser)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private const int SlowRequestThresholdMs = 500;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        var sw = Stopwatch.StartNew();

        var response = await next();

        sw.Stop();
        if (sw.ElapsedMilliseconds > SlowRequestThresholdMs)
            logger.LogWarning("Slow request {RequestName} took {ElapsedMs} ms (user: {User})",
                name, sw.ElapsedMilliseconds, currentUser.UserName ?? "anonymous");
        else
            logger.LogDebug("Handled {RequestName} in {ElapsedMs} ms", name, sw.ElapsedMilliseconds);

        return response;
    }
}
