namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>An event (<c>VEVENT</c>) of an iCalendar file, with the properties the meeting import uses (<see cref="ICalendarReader"/>).</summary>
/// <param name="EndDate">The last day of the event (inclusive), whereas iCalendar's <c>DTEND</c> of a whole-day event is the day after.</param>
public sealed record CalendarEvent(string Uid, string Summary, string? Description, string? Location, string? Status, DateOnly StartDate, DateOnly EndDate)
{
    public const string CancelledStatus = "CANCELLED";
    public const string ConfirmedStatus = "CONFIRMED";

    public bool IsCancelled => Status.EqualsCaseInsensitive(CancelledStatus);
    /// <summary>Confirmed, as opposed to tentative (<c>TENTATIVE</c>) or cancelled; FREMO's calendar marks an approved meeting so.</summary>
    public bool IsConfirmed => Status.EqualsCaseInsensitive(ConfirmedStatus);
}
