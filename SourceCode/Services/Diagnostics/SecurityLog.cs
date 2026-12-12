using Microsoft.Extensions.Logging;

namespace ModulesRegistry.Services.Diagnostics;

/// <summary>
/// Security events, event ids 1000–1999 (Migration step 2C.4, chapter I.1): successful sign-in and calls with a valid API key
/// are Information, everything else Warning.
/// </summary>
/// <remarks>
/// Only user ids are logged, never user names, e-mail addresses or passwords. A sign-in or password reset for an address
/// that has no user is logged without any id, and without the address.
/// </remarks>
public static partial class SecurityLog
{
    public const int SignedInEventId = 1001;
    public const int SignInFailedEventId = 1002;
    public const int SignInFailedUnknownUserEventId = 1003;
    public const int SignedOutEventId = 1004;
    public const int LockedOutEventId = 1005;
    public const int PasswordResetRequestedEventId = 1006;
    public const int PasswordResetUnknownUserEventId = 1007;
    public const int DocumentChangeDeniedEventId = 1008;
    public const int ApiCallerBlockedEventId = 1009;
    public const int McpRateLimitedEventId = 1010;
    public const int ApiKeyAuthenticatedEventId = 1011;
    public const int McpAuthenticatedEventId = 1012;
    public const int ApiCallerBlockLiftedEventId = 1013;

    [LoggerMessage(EventId = SignedInEventId, Level = LogLevel.Information, Message = "User {UserId} signed in")]
    public static partial void SignedIn(this ILogger logger, int userId);

    [LoggerMessage(EventId = SignInFailedEventId, Level = LogLevel.Warning, Message = "Sign-in failed for user {UserId}: {Reason}")]
    public static partial void SignInFailed(this ILogger logger, int userId, SignInFailure reason);

    [LoggerMessage(EventId = SignInFailedUnknownUserEventId, Level = LogLevel.Warning, Message = "Sign-in failed for an address that has no user")]
    public static partial void SignInFailedUnknownUser(this ILogger logger);

    [LoggerMessage(EventId = SignedOutEventId, Level = LogLevel.Warning, Message = "User {UserId} signed out")]
    public static partial void SignedOut(this ILogger logger, int userId);

    [LoggerMessage(EventId = LockedOutEventId, Level = LogLevel.Warning, Message = "User {UserId} is locked out after {FailedAttempts} failed sign-ins")]
    public static partial void LockedOut(this ILogger logger, int userId, int failedAttempts);

    [LoggerMessage(EventId = PasswordResetRequestedEventId, Level = LogLevel.Warning, Message = "Password reset requested for user {UserId}, request {Attempt}, limit reached: {LimitReached}")]
    public static partial void PasswordResetRequested(this ILogger logger, int userId, int attempt, bool limitReached);

    [LoggerMessage(EventId = PasswordResetUnknownUserEventId, Level = LogLevel.Warning, Message = "Password reset requested for an address that has no user")]
    public static partial void PasswordResetUnknownUser(this ILogger logger);

    [LoggerMessage(EventId = DocumentChangeDeniedEventId, Level = LogLevel.Warning, Message = "User {UserId} was refused to {Operation} a document of {ObjectType} {ObjectId}")]
    public static partial void DocumentChangeDenied(this ILogger logger, int userId, string operation, string objectType, int objectId);

    /// <summary>An IP address was blocked from <c>/api</c> and <c>/mcp</c> after calls without a valid API key; the address isn't logged.</summary>
    [LoggerMessage(EventId = ApiCallerBlockedEventId, Level = LogLevel.Warning, Message = "An address was blocked from the API key endpoints until {BlockedUntil} after calls without a valid API key")]
    public static partial void ApiCallerBlocked(this ILogger logger, DateTimeOffset blockedUntil);

    /// <summary>The block of an address was lifted: by the user's own call with a valid API key, or by an administrator; the address isn't logged.</summary>
    [LoggerMessage(EventId = ApiCallerBlockLiftedEventId, Level = LogLevel.Warning, Message = "The block from the API key endpoints of an address used by user {UserId} was lifted by user {LiftedByUserId}")]
    public static partial void ApiCallerBlockLifted(this ILogger logger, int userId, int liftedByUserId);

    /// <summary>A request to the MCP server was over the rate limit per API key or per IP address (<paramref name="partition"/>); neither is logged.</summary>
    [LoggerMessage(EventId = McpRateLimitedEventId, Level = LogLevel.Warning, Message = "An MCP request was rejected by the rate limit per {Partition}")]
    public static partial void McpRateLimited(this ILogger logger, string partition);

    /// <summary>A call to the public API (<c>/api</c>) with a valid API key; counted per user and month (<c>Logging.md</c>).</summary>
    [LoggerMessage(EventId = ApiKeyAuthenticatedEventId, Level = LogLevel.Information, Message = "User {UserId} called the API with an API key")]
    public static partial void ApiKeyAuthenticated(this ILogger logger, int userId);

    /// <summary>A request to the MCP server (<c>/mcp</c>) with a valid API key; counted per user and month (<c>Logging.md</c>).</summary>
    [LoggerMessage(EventId = McpAuthenticatedEventId, Level = LogLevel.Information, Message = "User {UserId} called the MCP server with an API key")]
    public static partial void McpAuthenticated(this ILogger logger, int userId);
}

public enum SignInFailure
{
    WrongPassword,
    AlreadyLockedOut,
    NoPerson,
}