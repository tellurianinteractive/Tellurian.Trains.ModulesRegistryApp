using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// When a scheduled task last started and completed, and what it did, written by <c>ScheduledTaskRunner</c>. Kept in the database,
/// since the app sleeps when idle and loses what it has in memory; a task that was due while the app slept runs when it wakes.
/// </summary>
/// <remarks>The key is the task's name, not an integer, so the rows aren't in the change log.</remarks>
public sealed class ScheduledTaskRun
{
    public required string Name { get; set; }
    public DateTimeOffset? LastStartedAt { get; set; }
    public DateTimeOffset? LastCompletedAt { get; set; }
    /// <summary>The summary of the last completed run, or why the last run failed.</summary>
    public string? LastResult { get; set; }
}

public static class ScheduledTaskRunExtensions
{
    public const int NameMaxLength = 50;
    public const int LastResultMaxLength = 200;

    extension(ModelBuilder builder)
    {
        internal void MapScheduledTaskRun() =>
            builder.Entity<ScheduledTaskRun>(entity =>
            {
                entity.ToTable("ScheduledTaskRun");
                entity.HasKey(r => r.Name).HasName("PK_ScheduledTaskRun");
                entity.Property(r => r.Name).HasMaxLength(NameMaxLength).IsRequired();
                entity.Property(r => r.LastResult).HasMaxLength(LastResultMaxLength);
            });
    }
}