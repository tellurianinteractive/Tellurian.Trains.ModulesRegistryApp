using System.Collections.Concurrent;

namespace ModulesRegistry.Services.Diagnostics;

/// <summary>
/// Counts each user's successful authentications per month and kind (<see cref="UserActivityKind"/>) and keeps the logins
/// (<see cref="UserLogin"/>) in memory, so a call doesn't write to the database; the scheduled task <c>UserActivitySaveTask</c> saves
/// them regularly and when the app stops. A singleton.
/// </summary>
/// <remarks>
/// Every sign-in is a login, but only the first API and MCP call of each user in each hour (UTC), since those authenticate on every call.
/// The hours are remembered in memory only, so after the app restarts, the first call in that hour is a login again.
/// </remarks>
public sealed class UserActivityRecorder(TimeProvider timeProvider)
{
    private readonly ConcurrentDictionary<(int UserId, DateOnly Month, UserActivityKind Kind), int> _counts = new();
    private readonly ConcurrentQueue<UserLogin> _logins = new();
    private readonly ConcurrentDictionary<(int UserId, UserActivityKind Kind), DateTimeOffset> _loginHours = new();

    public void Record(int userId, UserActivityKind kind)
    {
        if (userId <= 0) return;
        var now = timeProvider.GetUtcNow();
        _counts.AddOrUpdate((userId, new DateOnly(now.Year, now.Month, 1), kind), 1, (_, count) => count + 1);
        if (kind == UserActivityKind.SignIn || IsFirstInHour(userId, kind, now))
            _logins.Enqueue(new UserLogin { UserId = userId, Timestamp = now, Type = LoginType(kind) });
    }

    private static UserLoginType LoginType(UserActivityKind kind) => kind switch
    {
        UserActivityKind.SignIn => UserLoginType.Interactive,
        UserActivityKind.Api => UserLoginType.Api,
        UserActivityKind.Mcp => UserLoginType.Mcp,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private bool IsFirstInHour(int userId, UserActivityKind kind, DateTimeOffset now)
    {
        var hour = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero);
        var key = (userId, kind);
        while (true)
        {
            if (!_loginHours.TryGetValue(key, out var last))
            {
                if (_loginHours.TryAdd(key, hour)) return true;
            }
            else if (last >= hour) return false;
            else if (_loginHours.TryUpdate(key, hour, last)) return true;
        }
    }

    /// <summary>The counts recorded since the last call; they are no longer held here.</summary>
    public IReadOnlyList<UserActivity> TakeRecorded()
    {
        List<UserActivity> taken = [];
        foreach (var key in _counts.Keys)
        {
            if (_counts.TryRemove(key, out var count)) taken.Add(new UserActivity { UserId = key.UserId, Month = key.Month, Kind = key.Kind, Count = count });
        }
        return taken;
    }

    /// <summary>The logins recorded since the last call; they are no longer held here.</summary>
    public IReadOnlyList<UserLogin> TakeLogins()
    {
        List<UserLogin> taken = [];
        while (_logins.TryDequeue(out var login)) taken.Add(login);
        return taken;
    }

    /// <summary>Puts back counts that couldn't be saved, so they are saved the next time.</summary>
    public void Restore(IEnumerable<UserActivity> activities)
    {
        foreach (var activity in activities)
            _counts.AddOrUpdate((activity.UserId, activity.Month, activity.Kind), activity.Count, (_, count) => count + activity.Count);
    }

    /// <summary>Puts back logins that couldn't be saved, so they are saved the next time.</summary>
    public void Restore(IEnumerable<UserLogin> logins)
    {
        foreach (var login in logins) _logins.Enqueue(login);
    }
}