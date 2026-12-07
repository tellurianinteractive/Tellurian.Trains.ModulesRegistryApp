using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// Whether an external meeting is one already in the Registry: in the same country, with overlapping dates, and with at least one
/// significant word in common in the name, city or venue (the registered venue's name, postal name and the city it is near
/// included, so FREMO's "Kiel" matches "Schilksee near Kiel"). Two meetings in one country on the same days are different meetings
/// unless they share such a word.
/// </summary>
public static partial class ExternalMeetingMatching
{
    private const int ShortestSignificantWord = 4;

    // Words that say what a meeting is or where it is held in general, not which.
    private static readonly HashSet<string> GeneralWords = [with(StringComparer.OrdinalIgnoreCase),
        "fremo", "meeting", "treffen", "treffet", "treff", "träff", "träffen", "træf", "træffet", "modultreffen", "modulträff", "modultræf",
        "regionaltreffen", "basteltreffen", "fahrtreffen", "sommertreffen", "wintertreffen", "herbsttreffen", "frühjahrstreffen",
        "halle", "hallen", "hallerne", "sporthalle", "turnhalle", "mehrzweckhalle", "schule", "gemeinde", "near", "nahe", "bei",
        "epoche", "epoke", "spur", "with", "und", "och", "jahre", "jahr"];

    extension(ExternalMeeting external)
    {
        public bool IsSameMeetingAs(Meeting meeting) =>
            external.CountryCode.HasValue &&
            external.CountryCode.EqualsCaseInsensitive(meeting.OrganiserGroup?.Country?.IsoCode?.Trim()) &&
            meeting.StartDate.Date <= external.EndDate.ToDateTime(TimeOnly.MinValue) &&
            meeting.EndDate.Date >= external.StartDate.ToDateTime(TimeOnly.MinValue) &&
            SignificantWords(external.Name, external.CityName, external.VenueName)
                .Overlaps(SignificantWords(meeting.Name, meeting.CityName, meeting.VenueName, meeting.NearCityName,
                    meeting.VenueLocality?.Name, meeting.VenueLocality?.PostalName, meeting.VenueLocality?.NearCityName));
    }

    internal static HashSet<string> SignificantWords(params string?[] texts) =>
        [with(StringComparer.OrdinalIgnoreCase), .. texts
            .SelectMany(text => NotLetters().Split(text ?? string.Empty))
            .Where(word => word.Length >= ShortestSignificantWord && !GeneralWords.Contains(word))];

    [GeneratedRegex(@"\P{L}+")]
    private static partial Regex NotLetters();
}
