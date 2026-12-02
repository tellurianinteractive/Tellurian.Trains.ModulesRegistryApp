using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Services.Diagnostics;

namespace ModulesRegistry.Api.Mcp;

/// <summary>
/// The rate limit of the MCP server, so AI assistants can't use up the App Service's CPU quota: per API key
/// (<see cref="RegistryMcpServer.RequestsPerMinutePerKey"/>), and per IP address for requests without a key (<see cref="RegistryMcpServer.RequestsPerMinuteWithoutKey"/>).
/// </summary>
/// <remarks>
/// The limit is checked before authentication, so a rejected request doesn't read the database. A key counts whether it is valid or not;
/// the partition is a hash of the key, so keys aren't kept in memory. A rejected request is answered <c>429 Too Many Requests</c> with a
/// <c>Retry-After</c> header in seconds, and logged as a security event without the key or address.
/// </remarks>
internal sealed class McpRateLimiterPolicy : IRateLimiterPolicy<string>
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected { get; } = (context, _) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        var logger = context.HttpContext.RequestServices.GetService<ILogger<McpRateLimiterPolicy>>();
        logger?.McpRateLimited(HasApiKey(context.HttpContext.Request) ? "API key" : "IP address");
        return ValueTask.CompletedTask;
    };

    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        var apiKey = ApiKey(httpContext.Request);
        return apiKey is null
            ? Partition($"ip:{httpContext.Connection.RemoteIpAddress}", RegistryMcpServer.RequestsPerMinuteWithoutKey)
            : Partition($"key:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey)))}", RegistryMcpServer.RequestsPerMinutePerKey);
    }

    private static RateLimitPartition<string> Partition(string key, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = Window,
            QueueLimit = 0,
        });

    private static string? ApiKey(HttpRequest request) => ApiKeyAuthenticationHandler.ReadApiKey(request);

    private static bool HasApiKey(HttpRequest request) => ApiKey(request) is not null;
}