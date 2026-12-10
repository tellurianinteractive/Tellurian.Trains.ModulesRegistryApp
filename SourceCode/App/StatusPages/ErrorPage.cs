using System.Diagnostics;
using System.Net;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.StatusPages;

/// <summary>
/// The page shown when a request fails: <c>StatusPages/error.html</c>, served by the exception handler with status 500.
/// </summary>
/// <remarks>
/// <see cref="Diagnostics.UnhandledRequestExceptionHandler"/> logs the exception as Critical and writes this page;
/// <see cref="WriteAsync"/> is also the middleware's fallback. The page is a static file with all fully supported
/// languages, so showing it doesn't depend on Razor, localisation or content loading, any of which may be what failed.
/// </remarks>
public static class ErrorPage
{
    public const string FileName = "error.html";
    public const string UnavailableFileName = "unavailable.html";
    public const string RequestIdPlaceholder = "{{RequestId}}";

    /// <summary>The resource key of the answer when the database didn't answer; the API's problem details have it as <c>key</c>.</summary>
    public const string UnavailableKey = "DatabaseUnavailable";

    /// <summary>How long a client should wait before trying again when the database didn't answer, seconds.</summary>
    public const int RetryAfterSeconds = 30;

    /// <summary>The paths answered with JSON rather than a page: the public API, the app's own API and the MCP server.</summary>
    public static readonly IReadOnlyList<string> ApiPaths = ["/api", "/app", "/mcp"];

    private static readonly Lazy<string?> Template = new(() => Read(FileName));
    private static readonly Lazy<string?> UnavailableTemplate = new(() => Read(UnavailableFileName));

    private static string? Read(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "StatusPages", fileName);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder UseErrorPage() => app.UseExceptionHandler(errorApp => errorApp.Run(WriteAsync));
    }

    public static Task WriteAsync(HttpContext context) =>
        WritePageAsync(context, StatusCodes.Status500InternalServerError, Template.Value, "An unexpected error has occurred.");

    /// <summary>
    /// The answer when the database didn't answer, after the retries of opening a connection: status 503 with
    /// <c>Retry-After</c>, as problem details for the APIs (<see cref="ApiPaths"/>), else the page <c>unavailable.html</c>.
    /// </summary>
    public static async Task WriteUnavailableAsync(HttpContext context)
    {
        context.Response.Headers.RetryAfter = RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (IsApi(context.Request.Path))
        {
            context.Response.Headers.CacheControl = "no-store";
            await TypedResults.Problem(title: UnavailableKey.GetLocalizedString("en"), statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?> { ["key"] = UnavailableKey }).ExecuteAsync(context);
            return;
        }
        await WritePageAsync(context, StatusCodes.Status503ServiceUnavailable, UnavailableTemplate.Value, "The database didn't answer in time. Try again in a minute.");
    }

    /// <summary>Whether <paramref name="path"/> is one of the APIs, answered with JSON.</summary>
    public static bool IsApi(PathString path) => ApiPaths.Any(api => path.StartsWithSegments(api, StringComparison.OrdinalIgnoreCase));

    private static async Task WritePageAsync(HttpContext context, int statusCode, string? template, string plainText)
    {
        var requestId = Activity.Current?.Id ?? context.TraceIdentifier;
        context.Response.StatusCode = statusCode;
        context.Response.Headers.CacheControl = "no-store";
        if (template is null)
        {
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync($"{plainText} Reference: {requestId}");
            return;
        }
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(template.Replace(RequestIdPlaceholder, WebUtility.HtmlEncode(requestId)));
    }
}