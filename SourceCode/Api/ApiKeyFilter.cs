using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api;

/// <summary>
/// Checks an API key. Separated from <see cref="ApiKeyFilter"/> so the endpoints can be tested without a database.
/// </summary>
public interface IApiKeyValidator
{
    /// <summary>The user of a valid API key, with the claims a signed-in user has; null for a key that isn't valid.</summary>
    Task<ClaimsPrincipal?> FindPrincipalAsync(string? apiKey);

    /// <summary>
    /// The user of a valid API key with only the claims that identify the user (its object id and user id), for an authentication handler
    /// (<see cref="ApiKeyAuthenticationHandler"/>): ASP.NET Core's authentication adds the app's claims itself; null for a key that isn't valid.
    /// </summary>
    Task<ClaimsPrincipal?> FindIdentityAsync(string? apiKey) => FindPrincipalAsync(apiKey);
}

/// <summary>
/// The user of an API key gets the claims the app gives a signed-in user (its <see cref="IClaimsTransformation"/>), so the services
/// check permissions, and the change log records the user, as for the user's own requests.
/// </summary>
internal sealed class ApiKeyValidator(UserService userService, IClaimsTransformation claimsTransformation) : IApiKeyValidator
{
    public const string AuthenticationType = "ApiKey";

    public async Task<ClaimsPrincipal?> FindPrincipalAsync(string? apiKey) =>
        await FindIdentityAsync(apiKey) is { } principal ? await claimsTransformation.TransformAsync(principal) : null;

    public async Task<ClaimsPrincipal?> FindIdentityAsync(string? apiKey)
    {
        var user = await userService.FindByApiKeyAsync(apiKey);
        if (user is null) return null;
        return new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(AppClaimTypes.ObjectId, user.ObjectId.ToString()),
            new Claim(AppClaimTypes.UserId, user.Id.ToString(CultureInfo.InvariantCulture))], AuthenticationType));
    }
}

/// <summary>
/// Requires a valid API key on every <c>/api</c> endpoint: in the <c>X-API-Key</c> header, or in the <c>apiKey</c> query parameter.
/// Without one the response is <c>401 Unauthorized</c> with an empty body. With one, the request's user is the key's user
/// (<see cref="IApiKeyValidator.FindPrincipalAsync"/>), also when the request has a sign-in cookie. An address blocked after calls
/// without a valid key gets <c>403 Forbidden</c> until it calls with a valid one (<see cref="ApiCallerBlocking"/>). A HEAD request without
/// a key isn't counted: it gets nothing, and Module Draw before 0.18.0 sent one to find out whether the Registry answers (2026-12-12).
/// </summary>
public sealed class ApiKeyFilter(IApiKeyValidator validator, IApiCallerBlocks blocks, UserActivityRecorder activity, ILogger<ApiKeyFilter> logger) : IEndpointFilter
{
    public const string HeaderName = "X-API-Key";
    public const string QueryParameterName = "apiKey";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var apiKey = ReadApiKey(context.HttpContext.Request);
        var address = context.HttpContext.Connection.RemoteIpAddress;
        var blockedUntil = await blocks.BlockedUntilAsync(address);
        var principal = apiKey is null ? null : await validator.FindPrincipalAsync(apiKey);
        if (principal is null)
        {
            if (blockedUntil is { } until) return ApiCallerBlocking.BlockedResult(until);
            if (apiKey is null && HttpMethods.IsHead(context.HttpContext.Request.Method)) return TypedResults.Unauthorized();
            await ApiCallerBlocking.RegisterInvalidKeyAsync(blocks, address, logger);
            return TypedResults.Unauthorized();
        }
        if (blockedUntil.HasValue) await ApiCallerBlocking.LiftAsync(blocks, address, principal.UserId(), logger);
        context.HttpContext.User = principal;
        logger.ApiKeyAuthenticated(principal.UserId());
        activity.Record(principal.UserId(), UserActivityKind.Api);
        return await next(context);
    }

    private static string? ReadApiKey(HttpRequest request)
    {
        if (request.Headers.TryGetValue(HeaderName, out var headerValue))
        {
            var header = headerValue.ToString();
            if (!string.IsNullOrWhiteSpace(header)) return header;
        }
        return request.Query.TryGetValue(QueryParameterName, out var queryValue) && !string.IsNullOrWhiteSpace(queryValue.ToString()) ? queryValue.ToString() : null;
    }
}