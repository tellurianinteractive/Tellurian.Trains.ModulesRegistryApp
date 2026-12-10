using Microsoft.AspNetCore.Diagnostics;
using ModulesRegistry.Data.Resilience;
using ModulesRegistry.StatusPages;

namespace ModulesRegistry.Diagnostics;

/// <summary>
/// Logs an exception that no endpoint handled as Critical and shows the error page (<c>StatusPages/error.html</c>);
/// when the database didn't answer (<see cref="DatabaseUnavailable"/>), logs it as an Error and answers 503: the page
/// <c>StatusPages/unavailable.html</c>, or for the APIs problem details (<see cref="ErrorPage.WriteUnavailableAsync"/>).
/// </summary>
/// <remarks>
/// Since it returns true, the exception handler middleware doesn't write its own Error entry (.NET 10 and later),
/// so the exception is logged once. Used outside Development, through <see cref="ErrorPage"/>.
/// </remarks>
public sealed class UnhandledRequestExceptionHandler(ILogger<UnhandledRequestExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var path = httpContext.Request.Path.Value ?? "/";
        if (DatabaseUnavailable.Is(exception))
        {
            logger.DatabaseUnavailable(exception, httpContext.Request.Method, path);
            await ErrorPage.WriteUnavailableAsync(httpContext);
            return true;
        }
        logger.UnhandledRequestException(exception, httpContext.Request.Method, path);
        await ErrorPage.WriteAsync(httpContext);
        return true;
    }
}