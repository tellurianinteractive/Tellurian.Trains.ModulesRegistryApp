using ModulesRegistry.Services.Diagnostics;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Adds the authentications counted in memory (<see cref="UserActivityRecorder"/>) to <see cref="UserActivity"/> and saves the logins
/// to <see cref="UserLogin"/>, every 30 minutes and when the app stops. Those of users deleted meanwhile are dropped; when the save fails,
/// they are put back for the next time.
/// </summary>
public sealed class UserActivitySaveTask(IDbContextFactory<ModulesDbContext> factory, UserActivityRecorder recorder) : IScheduledTask
{
    public string Name => "UserActivitySave";
    public TaskSchedule Schedule { get; } = TaskSchedule.Every(TimeSpan.FromMinutes(30));
    public bool RunsAtShutdown => true;

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var recorded = recorder.TakeRecorded();
        var logins = recorder.TakeLogins();
        if (recorded.Count == 0 && logins.Count == 0) return "No authentications to save";
        try
        {
            await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var userIds = recorded.Select(a => a.UserId).Concat(logins.Select(l => l.UserId)).Distinct().ToList();
            var months = recorded.Select(a => a.Month).Distinct().ToList();
            var existingUserIds = (await dbContext.Users.Where(u => userIds.Contains(u.Id)).Select(u => u.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();
            var stored = await dbContext.UserActivities.Where(a => userIds.Contains(a.UserId) && months.Contains(a.Month)).ToListAsync(cancellationToken).ConfigureAwait(false);
            var saved = recorded.Where(a => existingUserIds.Contains(a.UserId)).ToList();
            foreach (var activity in saved)
            {
                var row = stored.SingleOrDefault(s => s.UserId == activity.UserId && s.Month == activity.Month && s.Kind == activity.Kind);
                if (row is null) dbContext.UserActivities.Add(activity);
                else row.Count += activity.Count;
            }
            var savedLogins = logins.Where(l => existingUserIds.Contains(l.UserId)).ToList();
            dbContext.UserLogins.AddRange(savedLogins);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return $"{saved.Sum(a => a.Count)} authentications of {saved.Select(a => a.UserId).Distinct().Count()} users and {savedLogins.Count} logins saved";
        }
        catch
        {
            recorder.Restore(recorded);
            recorder.Restore(logins);
            throw;
        }
    }
}