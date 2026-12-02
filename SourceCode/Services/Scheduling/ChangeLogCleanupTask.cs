using ModulesRegistry.Data.ChangeTracking;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Deletes change log rows older than <see cref="ChangeLogOptions.MaxAgeDays"/>, every night. The oldest rows first, by id (ids follow
/// time), in batches; times are compared in memory, since SQLite can't compare <see cref="DateTimeOffset"/>.
/// </summary>
public sealed class ChangeLogCleanupTask(IDbContextFactory<ModulesDbContext> factory, IOptions<ChangeLogOptions> options, TimeProvider timeProvider) : IScheduledTask
{
    private const int BatchSize = 500;

    public string Name => "ChangeLogCleanup";
    public TaskSchedule Schedule { get; } = TaskSchedule.Daily(new TimeOnly(2, 0));

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var maxAgeDays = options.Value.MaxAgeDays;
        var cutoff = timeProvider.GetUtcNow().AddDays(-maxAgeDays);
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var deleted = 0;
        while (true)
        {
            var batch = await dbContext.ChangeLogs.OrderBy(c => c.Id).Take(BatchSize).Select(c => new { c.Id, c.ChangedAt }).ToListAsync(cancellationToken).ConfigureAwait(false);
            var ids = batch.TakeWhile(c => c.ChangedAt < cutoff).Select(c => c.Id).ToList();
            if (ids.Count == 0) break;
            deleted += await dbContext.ChangeLogs.Where(c => ids.Contains(c.Id)).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            if (ids.Count < batch.Count) break;
        }
        return $"{deleted} change log rows older than {maxAgeDays} days removed";
    }
}