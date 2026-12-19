using System.Globalization;

namespace ModulesRegistry.Pages.Administration;

/// <summary>
/// The days of the change log page's filter, from the query string. Without the first day in the address, it is <see cref="DefaultDays"/>
/// days ago; an emptied field (<c>from=</c>) means no limit, and so does a day outside this century, as while its year is typed.
/// </summary>
public static class ChangeLogQuery
{
    public const int DefaultDays = 30;

    public static DateOnly? From(string? value, DateOnly today) => value is null ? today.AddDays(-DefaultDays) : Day(value);

    public static DateOnly? Day(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day.Year is >= 2000 and < 2100 ? day : null;

    public static string FieldValue(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
}
