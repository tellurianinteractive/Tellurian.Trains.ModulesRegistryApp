namespace ModulesRegistry.Services.Scheduling;

/// <summary>The settings of the scheduled tasks, in the section <c>ScheduledTasks</c> of <c>appsettings.json</c>.</summary>
public sealed class ScheduledTaskOptions
{
    public const string SectionName = "ScheduledTasks";

    /// <summary>
    /// Whether the scheduled tasks run in production; they never run in other environments, since a local app may use the
    /// production database.
    /// </summary>
    public bool Enabled { get; set; } = true;
}