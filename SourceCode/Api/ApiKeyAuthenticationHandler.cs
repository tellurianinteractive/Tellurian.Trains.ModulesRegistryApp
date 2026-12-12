using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api;

/// <summary>
/// Authentication with an API key in the <c>X-API-Key</c> header, or as a bearer token (<c>Authorization: Bearer</c>) for clients that can
/// only send that, such as the Claude API's MCP connector (2026-12-02), for endpoints that aren't minimal API handlers and so can't have
/// the <see cref="ApiKeyFilter"/>, such as the MCP server (<see cref="Mcp.RegistryMcpServer"/>). Not in the query string: an address
/// is written to logs. ASP.NET Core's authentication adds the app's claims (its <see cref="IClaimsTransformation"/>) to the user.
/// </summary>
/// <remarks>
/// Without a key, or with one that isn't valid, an endpoint that requires the scheme answers <c>401 Unauthorized</c>, and the call is
/// counted (<see cref="IApiCallerBlocks"/>). An address blocked after such calls gets <c>403 Forbidden</c> (<see cref="ApiCallerBlocking"/>),
/// until it calls with a valid key.
/// </remarks>
internal sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory loggerFactory, UrlEncoder encoder, IApiKeyValidator validator, IApiCallerBlocks blocks, UserActivityRecorder activity)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "ApiKey";
    private const string BearerPrefix = "Bearer ";
    private const string BlockedUntilItem = "ApiKeyAuthentication.BlockedUntil";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var apiKey = ReadApiKey(Request);
        var address = Context.Connection.RemoteIpAddress;
        var blockedUntil = await blocks.BlockedUntilAsync(address);
        var hasKey = !string.IsNullOrWhiteSpace(apiKey);
        if (hasKey && await validator.FindIdentityAsync(apiKey) is { } principal)
        {
            if (blockedUntil.HasValue) await ApiCallerBlocking.LiftAsync(blocks, address, principal.UserId(), Logger);
            Logger.McpAuthenticated(principal.UserId());
            activity.Record(principal.UserId(), UserActivityKind.Mcp);
            return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
        }
        if (blockedUntil.HasValue)
        {
            Context.Items[BlockedUntilItem] = blockedUntil.Value;
            return AuthenticateResult.Fail("The address is blocked after calls without a valid API key.");
        }
        await ApiCallerBlocking.RegisterInvalidKeyAsync(blocks, address, Logger);
        return hasKey ? AuthenticateResult.Fail("The API key is not valid.") : AuthenticateResult.NoResult();
    }

    /// <summary>The API key in the <c>X-API-Key</c> header, or else the bearer token; null without either.</summary>
    internal static string? ReadApiKey(HttpRequest request)
    {
        var header = request.Headers[ApiKeyFilter.HeaderName].ToString();
        if (!string.IsNullOrWhiteSpace(header)) return header;
        var authorization = request.Headers.Authorization.ToString();
        if (!authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        var token = authorization[BearerPrefix.Length..].Trim();
        return token.Length > 0 ? token : null;
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (Context.Items[BlockedUntilItem] is DateTimeOffset blockedUntil)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            Response.ContentType = "text/plain; charset=utf-8";
            await Response.WriteAsync(ApiCallerBlocking.BlockedText(blockedUntil));
            return;
        }
        await base.HandleChallengeAsync(properties);
    }
}