namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// A meeting as read from an external calendar (<see cref="IMeetingCalendar"/>), before it is matched with the Registry's meetings
/// (<see cref="Implementations.MeetingImportService"/>).
/// </summary>
public sealed record ExternalMeeting
{
    /// <summary>The meeting's unique and lasting id in its calendar, such as an iCalendar UID; stored as <see cref="Meeting.ExternalUid"/>.</summary>
    public required string Uid { get; init; }
    public required string Name { get; init; }
    public required DateOnly StartDate { get; init; }
    /// <summary>The last day of the meeting (inclusive).</summary>
    public required DateOnly EndDate { get; init; }
    public required string CityName { get; init; }
    public string? VenueName { get; init; }
    /// <summary>The two-letter ISO code of the meeting's country; null when unknown, and then the meeting is not added.</summary>
    public string? CountryCode { get; init; }
    /// <summary>The scales as the calendar gives them, such as "H0" and "0 (USA)"; stored in <see cref="Meeting.Scales"/>.</summary>
    public IReadOnlyList<string> Scales { get; init; } = [];
    public bool IsCancelled { get; init; }
    /// <summary>Approved by the calendar's organisation; a meeting not yet approved is planned.</summary>
    public bool IsApproved { get; init; }
    /// <summary>The address of the meeting's page in the external calendar.</summary>
    public string? Link { get; init; }
    /// <summary>Whether <see cref="Link"/> leads to the meeting's own page, and not to the calendar's start page since the meeting's isn't known.</summary>
    public bool IsLinkToMeeting { get; init; }
    /// <summary>The description as plain text.</summary>
    public string? Details { get; init; }
}
