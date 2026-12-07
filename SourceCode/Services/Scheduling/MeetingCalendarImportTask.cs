using ModulesRegistry.Services.Implementations;
using ModulesRegistry.Services.MeetingCalendars;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Brings the meetings of the external calendars (<see cref="IMeetingCalendar"/>) into the Registry every night
/// (<see cref="MeetingImportService"/>). When a calendar can't be read, the run fails and is tried again later; the calendars already
/// imported in that run are saved.
/// </summary>
public sealed class MeetingCalendarImportTask(IEnumerable<IMeetingCalendar> calendars, MeetingImportService importer, TimeProvider timeProvider) : IScheduledTask
{
    public string Name => "MeetingCalendarImport";
    public TaskSchedule Schedule { get; } = TaskSchedule.Daily(new TimeOnly(3, 0));

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        List<string> summaries = [];
        foreach (var calendar in calendars)
        {
            var meetings = await calendar.GetMeetingsAsync(today, cancellationToken).ConfigureAwait(false);
            var result = await importer.ImportAsync(meetings, today, cancellationToken).ConfigureAwait(false);
            summaries.Add($"{calendar.Name}: {meetings.Count} read, {result}");
        }
        return summaries.Count == 0 ? "No meeting calendars" : string.Join("; ", summaries);
    }
}
