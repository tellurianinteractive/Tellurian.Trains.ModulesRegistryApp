using System.Text;

namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// Reads the events of an iCalendar file (RFC 5545): folded lines are joined, escaped texts unescaped, and only the properties of
/// <see cref="CalendarEvent"/> are kept. Events without a UID, a summary or a valid start are left out.
/// </summary>
public static class ICalendarReader
{
    public static IReadOnlyList<CalendarEvent> Read(string text)
    {
        List<CalendarEvent> events = [];
        Dictionary<string, (string Parameters, string Value)>? properties = null;
        foreach (var line in UnfoldedLines(text))
        {
            if (line.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase)) properties = new(StringComparer.OrdinalIgnoreCase);
            else if (line.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                if (properties is not null && Event(properties) is { } calendarEvent) events.Add(calendarEvent);
                properties = null;
            }
            else if (properties is not null && Property(line) is { } property) properties.TryAdd(property.Name, (property.Parameters, property.Value));
        }
        return events;
    }

    private static IEnumerable<string> UnfoldedLines(string text)
    {
        var current = new StringBuilder();
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Length > 0 && trimmed[0] is ' ' or '\t')
            {
                current.Append(trimmed, 1, trimmed.Length - 1);
                continue;
            }
            if (current.Length > 0) yield return current.ToString();
            current.Clear().Append(trimmed);
        }
        if (current.Length > 0) yield return current.ToString();
    }

    // NAME;PARAM=x:VALUE; a colon inside a quoted parameter value is not the separator.
    private static (string Name, string Parameters, string Value)? Property(string line)
    {
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"') quoted = !quoted;
            else if (line[i] == ':' && !quoted)
            {
                var head = line[..i];
                var separator = head.IndexOf(';');
                return separator < 0 ? (head, string.Empty, line[(i + 1)..]) : (head[..separator], head[(separator + 1)..], line[(i + 1)..]);
            }
        }
        return null;
    }

    private static CalendarEvent? Event(Dictionary<string, (string Parameters, string Value)> properties)
    {
        var uid = Text(properties, "UID");
        var summary = Text(properties, "SUMMARY");
        if (uid is null || summary is null || !properties.TryGetValue("DTSTART", out var start) || Date(start.Value) is not { } startDate) return null;
        var endDate = startDate;
        if (properties.TryGetValue("DTEND", out var end) && Date(end.Value) is { } dtEnd)
        {
            // A whole day's DTEND is the day after the event; a time's DTEND is within its last day.
            endDate = IsDateOnly(end) ? dtEnd.AddDays(-1) : dtEnd;
            if (endDate < startDate) endDate = startDate;
        }
        return new(uid, summary, Text(properties, "DESCRIPTION"), Text(properties, "LOCATION"), Text(properties, "STATUS"), startDate, endDate);
    }

    private static bool IsDateOnly((string Parameters, string Value) property) =>
        property.Parameters.Contains("VALUE=DATE", StringComparison.OrdinalIgnoreCase) && !property.Parameters.Contains("VALUE=DATE-TIME", StringComparison.OrdinalIgnoreCase) ||
        property.Value.Trim().Length == 8;

    private static DateOnly? Date(string value) =>
        value.Trim().Length >= 8 && DateOnly.TryParseExact(value.Trim()[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static string? Text(Dictionary<string, (string Parameters, string Value)> properties, string name) =>
        properties.TryGetValue(name, out var property) ? Unescaped(property.Value).Trim().OrNullIfEmpty : null;

    private static string Unescaped(string value)
    {
        var result = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length)
            {
                i++;
                result.Append(value[i] is 'n' or 'N' ? '\n' : value[i]);
            }
            else result.Append(value[i]);
        }
        return result.ToString();
    }
}
