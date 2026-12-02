namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Deletes meetings that ended more than <see cref="ScheduledTaskOptions.PurgeMeetingAfterDays"/> days ago, on the first of each month,
/// with everything that belongs to them (participants, layouts and registrations, by the database's delete triggers).
/// </summary>
/// <remarks>
/// One meeting at a time, so a meeting that can't be deleted (something else in the database refers to it) doesn't stop the others;
/// its id is in the summary.
/// </remarks>
public sealed class MeetingPurgeTask(IDbContextFactory<ModulesDbContext> factory, IOptions<ScheduledTaskOptions> options, TimeProvider timeProvider) : IScheduledTask
{
    public string Name => "MeetingPurge";
    public TaskSchedule Schedule { get; } = TaskSchedule.Monthly(1, new TimeOnly(3, 0));

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var days = options.Value.PurgeMeetingAfterDays;
        if (days <= 0) return "Deleting old meetings is turned off";
        var endedBefore = timeProvider.GetUtcNow().Date.AddDays(-days);
        List<int> ids;
        await using (var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false))
        {
            ids = await dbContext.Meetings.Where(m => m.EndDate < endedBefore).Select(m => m.Id).ToListAsync(cancellationToken).ConfigureAwait(false);
        }
        var removed = 0;
        List<int> failed = [];
        foreach (var id in ids)
        {
            await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var meeting = await dbContext.Meetings.FindAsync([id], cancellationToken).ConfigureAwait(false);
            if (meeting is null) continue;
            dbContext.Meetings.Remove(meeting);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                removed++;
            }
            catch (DbUpdateException)
            {
                failed.Add(id);
            }
        }
        var summary = $"{removed} meetings that ended more than {days} days ago removed";
        return failed.Count == 0 ? summary : $"{summary}, {failed.Count} could not be removed (ids {string.Join(", ", failed)})";
    }
}