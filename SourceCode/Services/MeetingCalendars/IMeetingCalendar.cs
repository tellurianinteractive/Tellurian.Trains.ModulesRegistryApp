namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// An external site's calendar of meetings, read every night by <see cref="Scheduling.MeetingCalendarImportTask"/>. Each site has its
/// own implementation, registered as scoped (<c>AddScoped&lt;IMeetingCalendar, XxxMeetingCalendar&gt;()</c>); its HTTP requests use
/// the named client <see cref="HttpClientName"/>. A site that requires signing in takes its account from the App Service settings,
/// never from files in the repository.
/// </summary>
public interface IMeetingCalendar
{
    public const string HttpClientName = "MeetingCalendars";

    /// <summary>A short name for the log, such as "FREMO".</summary>
    string Name { get; }

    /// <summary>The meetings that end on or after <paramref name="fromDate"/>, cancelled ones included.</summary>
    Task<IReadOnlyList<ExternalMeeting>> GetMeetingsAsync(DateOnly fromDate, CancellationToken cancellationToken = default);
}
