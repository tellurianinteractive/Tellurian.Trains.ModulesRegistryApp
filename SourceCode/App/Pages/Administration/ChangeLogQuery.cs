using System.Globalization;

namespace ModulesRegistry.Pages.Administration;

/// <summary>
/// The days of the change log page's filter, from the query string. Without days in the address, today's changes are shown. An
/// emptied field (<c>from=</c>) means no limit, and so does a day outside this century, as while its year is typed.
/// </summary>
public static class ChangeLogQuery
{
    /// <summary>A day of the filter; <paramref name="defaultDay"/> when the address doesn't have it.</summary>
    public static DateOnly? Day(string? value, DateOnly defaultDay) => value is null ? defaultDay :
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day.Year is >= 2000 and < 2100 ? day : null;

    public static string FieldValue(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
}
