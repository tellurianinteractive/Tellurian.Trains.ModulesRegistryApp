using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Reads the meetings' external pages every night (<see cref="MeetingPageImportService"/>), after <see cref="MeetingCalendarImportTask"/>
/// has brought in new meetings and changed links.
/// </summary>
public sealed class MeetingPageImportTask(MeetingPageImportService importer) : IScheduledTask
{
    public string Name => "MeetingPageImport";
    public TaskSchedule Schedule { get; } = TaskSchedule.Daily(new TimeOnly(3, 10));

    public async Task<string> RunAsync(CancellationToken cancellationToken) =>
        (await importer.ImportAsync(cancellationToken).ConfigureAwait(false)).ToString();
}