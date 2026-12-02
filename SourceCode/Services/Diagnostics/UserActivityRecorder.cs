using System.Collections.Concurrent;

namespace ModulesRegistry.Services.Diagnostics;

/// <summary>
/// Counts each user's successful authentications per month and kind (<see cref="UserActivityKind"/>) in memory, so a call doesn't
/// write to the database; the scheduled task <c>UserActivitySaveTask</c> adds the counts to <see cref="UserActivity"/> regularly and when
/// the app stops. A singleton.
/// </summary>
public sealed class UserActivityRecorder(TimeProvider timeProvider)
{
    private readonly ConcurrentDictionary<(int UserId, DateOnly Month, UserActivityKind Kind), int> _counts = new();

    public void Record(int userId, UserActivityKind kind)
    {
        if (userId <= 0) return;
        var now = timeProvider.GetUtcNow();
        _counts.AddOrUpdate((userId, new DateOnly(now.Year, now.Month, 1), kind), 1, (_, count) => count + 1);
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

    /// <summary>Puts back counts that couldn't be saved, so they are saved the next time.</summary>
    public void Restore(IEnumerable<UserActivity> activities)
    {
        foreach (var activity in activities)
            _counts.AddOrUpdate((activity.UserId, activity.Month, activity.Kind), activity.Count, (_, count) => count + activity.Count);
    }
}