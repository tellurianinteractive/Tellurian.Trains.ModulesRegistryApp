using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api;

/// <summary>
/// What the endpoints that take API keys (<see cref="ApiKeyFilter"/> for <c>/api</c>, <see cref="ApiKeyAuthenticationHandler"/> for
/// <c>/mcp</c>) do with calls without a valid API key, none or an invalid one (decided 2026-12-02): each is counted
/// (<see cref="IApiCallerBlocks"/>), and a blocked address gets <c>403 Forbidden</c> with a short text that says until when. A valid
/// API key always works, and lifts the block of the address it is used from (2026-12-12).
/// </summary>
internal static class ApiCallerBlocking
{
    /// <summary>The text of the answer to a blocked address, in English, with the time in UTC.</summary>
    public static string BlockedText(DateTimeOffset blockedUntil) =>
        $"Blocked until {blockedUntil.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC after calls without a valid API key from this address. A call with a valid API key lifts the block.";

    public static IResult BlockedResult(DateTimeOffset blockedUntil) =>
        TypedResults.Text(BlockedText(blockedUntil), "text/plain", Encoding.UTF8, StatusCodes.Status403Forbidden);

    /// <summary>Lifts the block of the address that the user called from with a valid key, and logs it.</summary>
    public static async Task LiftAsync(IApiCallerBlocks blocks, IPAddress? address, int userId, ILogger logger)
    {
        await blocks.LiftAsync(address);
        logger.ApiCallerBlockLifted(userId, userId);
    }

    /// <summary>Counts a call without a valid key, and logs it as a security event when the address became blocked by it.</summary>
    public static async Task RegisterInvalidKeyAsync(IApiCallerBlocks blocks, IPAddress? address, ILogger logger)
    {
        if (await blocks.RegisterInvalidKeyAsync(address) is { } blockedUntil) logger.ApiCallerBlocked(blockedUntil);
    }
}