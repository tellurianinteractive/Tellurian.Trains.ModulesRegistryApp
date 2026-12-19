using ModulesRegistry.Resources;
using ModulesRegistry.Services.Localization;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Module meetings, their layouts and the meeting venues, as plain summaries for other systems, such as the MCP server.
/// </summary>
/// <remarks>
/// No personal data (decided 2026-12-02): no participants, contact persons or access keys; only the organising groups' names and the
/// number of participants in each layout. Meetings that are internal to the organising group are left out, as in the public API. The
/// meeting's link to more information and its texts (details, accommodation, food) are shown as the organiser wrote them. A venue is
/// only a locality marked as a meeting venue, with its address and position, never module storages. What the meeting's external page
/// says about its theme (<see cref="MeetingPage"/>) is stored without email addresses and phone numbers.
/// </remarks>
public sealed class MeetingSummaryService(IDbContextFactory<ModulesDbContext> factory, ITimeProvider timeProvider)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly ITimeProvider TimeProvider = timeProvider;

    /// <summary>
    /// The meetings that end on or after <paramref name="fromDate"/> (today when not given) and start on or before
    /// <paramref name="toDate"/>, whose name, city or venue contains <paramref name="query"/>, in <paramref name="country"/> (a two-letter
    /// code of the organiser's or the venue's country), with a layout in <paramref name="scale"/>, and of <paramref name="meetingType"/>,
    /// when given. Cancelled meetings only when <paramref name="includeCancelled"/>. Ordered by start date; at most
    /// <paramref name="limit"/>, with the total number found.
    /// With a <paramref name="theme"/> (alternative words separated by commas, <see cref="ThemeWords"/>) only the meetings with any of
    /// them in the name, details, layouts or external page, those with most of the words first, with excerpts that show them.
    /// </summary>
    public async Task<MeetingSearchResult> SearchMeetingsAsync(
        string? query = null, string? country = null, DateOnly? fromDate = null, DateOnly? toDate = null, string? scale = null,
        MeetingType? meetingType = null, bool includeCancelled = false, string? language = null, int limit = 50, string? theme = null)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        var from = (fromDate ?? TimeProvider.Today).ToDateTime(TimeOnly.MinValue);
        DateTime? to = toDate?.ToDateTime(TimeOnly.MaxValue);
        int? type = meetingType is null ? null : (int)meetingType;
        using var dbContext = Factory.CreateDbContext();
        var meetings = await PublicMeetings(dbContext)
            .Where(m => m.EndDate >= from && (to == null || m.StartDate <= to))
            .Where(m => type == null || m.MeetingType == type)
            .Where(m => includeCancelled || m.Status != (int)MeetingStatus.Canceled)
            .ToListAsync().ConfigureAwait(false);
        var found = meetings
            .Where(m => query.IsEmpty || Contains(m.Name, query) || Contains(m.CityName, query) || Contains(m.VenueName, query) || Contains(m.VenueLocality?.Name, query))
            .Where(m => country.IsEmpty || IsInCountry(m, country))
            .Where(m => scale.IsEmpty || m.ScaleNames.Any(s => scale.Trim().Equals(s, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(m => m.StartDate).ThenBy(m => m.Name, StringComparer.Create(culture, true))
            .ToList();
        var shown = Math.Max(0, limit);
        if (ThemeWords.From(theme) is not { } words) return new(found.Count, [.. found.Take(shown).Select(m => Summary(m, culture))]);

        var ids = found.Select(m => m.Id).ToList();
        var pages = await dbContext.MeetingPages.AsNoTracking()
            .Where(p => ids.Contains(p.MeetingId))
            .ToDictionaryAsync(p => p.MeetingId, p => p.Text).ConfigureAwait(false);
        var matching = found
            .Select(m => (Meeting: m, Match: words.Match([pages.GetValueOrDefault(m.Id), m.Name, m.Details, .. m.Layouts.SelectMany(l => new[] { l.Theme, l.Details })])))
            .Where(m => m.Match is not null)
            .OrderByDescending(m => m.Match!.Words.Count)
            .ToList();
        return new(matching.Count, [.. matching.Take(shown).Select(m => Summary(m.Meeting, culture) with { ThemeMatch = m.Match })]);
    }

    /// <summary>A meeting with its texts, link, venue and layouts; null when there is none, or it is internal to the organising group.</summary>
    public async Task<MeetingDetails?> FindMeetingAsync(int meetingId, string? language = null)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        using var dbContext = Factory.CreateDbContext();
        var meeting = await PublicMeetings(dbContext)
            .Include(m => m.Layouts).ThenInclude(l => l.OrganisingGroup)
            .SingleOrDefaultAsync(m => m.Id == meetingId).ConfigureAwait(false);
        if (meeting is null) return null;
        var participants = await dbContext.LayoutParticipants.AsNoTracking()
            .Where(lp => lp.Layout.MeetingId == meetingId && lp.MeetingParticipant.CancellationTime == null)
            .GroupBy(lp => lp.LayoutId)
            .Select(g => new { LayoutId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.LayoutId, g => g.Count).ConfigureAwait(false);
        var venue = meeting.VenueLocality is { IsMeetingVenue: true } locality
            ? Venue(locality, await UpcomingMeetingsAsync(dbContext, [locality.Id]).ConfigureAwait(false), culture)
            : null;
        var page = await dbContext.MeetingPages.AsNoTracking().SingleOrDefaultAsync(p => p.MeetingId == meetingId).ConfigureAwait(false);
        var summary = Summary(meeting, culture);
        return new(
            summary,
            meeting.Details.OrNullIfEmpty,
            meeting.Accomodation.OrNullIfEmpty,
            meeting.Food.OrNullIfEmpty,
            meeting.ExternalLink.OrNullIfEmpty,
            meeting.MeetingType == (int)MeetingType.ModuleMeeting ? meeting.LatestArrivalTimeWithModules : null,
            meeting.MeetingType == (int)MeetingType.ModuleMeeting ? meeting.EarliestDepartureTimeWithModules : null,
            venue,
            [.. meeting.Layouts.OrderBy(l => l.PrimaryModuleStandard?.Scale?.Denominator).ThenBy(l => l.ShortName).Select(l => Layout(l, participants.GetValueOrDefault(l.Id)))],
            page is null ? null : new(page.Text, page.Address, page.FetchedAt));
    }

    /// <summary>
    /// The meeting venues whose name, postal name or nearby city contains <paramref name="query"/>, in <paramref name="country"/> (a
    /// two-letter code), when given, with their address, position, description in <paramref name="language"/> and number of upcoming
    /// meetings. Ordered by country and name; at most <paramref name="limit"/>, with the total number found.
    /// </summary>
    public async Task<VenueSearchResult> SearchVenuesAsync(string? query = null, string? country = null, string? language = null, int limit = 50)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        using var dbContext = Factory.CreateDbContext();
        var venues = await dbContext.Localities.AsNoTracking()
            .Where(l => l.IsMeetingVenue)
            .Include(l => l.Country)
            .ToListAsync().ConfigureAwait(false);
        var found = venues
            .Where(v => query.IsEmpty || Contains(v.Name, query) || Contains(v.PostalName, query) || Contains(v.NearCityName, query))
            .Where(v => country.IsEmpty || country.Trim().Equals(v.Country?.IsoCode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(v => v.Country?.IsoCode, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var shown = found.Take(Math.Max(0, limit)).ToList();
        var upcoming = await UpcomingMeetingsAsync(dbContext, [.. shown.Select(v => v.Id)]).ConfigureAwait(false);
        return new(found.Count, [.. shown.Select(v => Venue(v, upcoming, culture))]);
    }

    #region Helpers

    // The meetings anyone may see, with what a summary needs: never those internal to the organising group.
    private static IQueryable<Meeting> PublicMeetings(ModulesDbContext dbContext) =>
        dbContext.Meetings.AsNoTracking()
            .Where(m => !m.IsOrganiserInternal)
            .Include(m => m.OrganiserGroup).ThenInclude(g => g.Country)
            .Include(m => m.GroupDomain)
            .Include(m => m.VenueLocality).ThenInclude(l => l!.Country)
            .Include(m => m.Layouts).ThenInclude(l => l.PrimaryModuleStandard).ThenInclude(s => s.Scale)
            .AsSplitQuery();

    private async Task<Dictionary<int, int>> UpcomingMeetingsAsync(ModulesDbContext dbContext, IReadOnlyList<int> venueIds)
    {
        var today = TimeProvider.Today.ToDateTime(TimeOnly.MinValue);
        return await dbContext.Meetings.AsNoTracking()
            .Where(m => m.VenueLocalityId != null && venueIds.Contains(m.VenueLocalityId.Value) && m.EndDate >= today && !m.IsOrganiserInternal && m.Status != (int)MeetingStatus.Canceled)
            .GroupBy(m => m.VenueLocalityId!.Value)
            .Select(g => new { VenueId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.VenueId, g => g.Count).ConfigureAwait(false);
    }

    private MeetingSummary Summary(Meeting meeting, CultureInfo culture)
    {
        var showsTime = meeting.ShowTime();
        var venue = meeting.VenueLocality is { IsMeetingVenue: true } locality ? locality : null;
        return new(
            meeting.Id,
            meeting.Name,
            Text(((MeetingType)meeting.MeetingType).ToString(), culture),
            Text(meeting.StatusResourceName(TimeProvider.LocalTime), culture),
            meeting.IsCancelled(),
            DateOnly.FromDateTime(meeting.StartDate),
            DateOnly.FromDateTime(meeting.EndDate),
            showsTime ? TimeOnly.FromDateTime(meeting.StartDate) : null,
            showsTime ? TimeOnly.FromDateTime(meeting.EndDate) : null,
            meeting.Organiser(),
            meeting.OrganiserGroup?.Country?.IsoCode?.ToUpperInvariant(),
            meeting.CityName.OrNullIfEmpty ?? venue?.PostalName,
            meeting.VenueName.OrNullIfEmpty ?? venue?.Name,
            venue?.Id,
            meeting.ScaleNames);
    }

    private static LayoutSummary Layout(Layout layout, int participants) => new(
        layout.Id,
        layout.ShortName.OrNullIfEmpty,
        layout.Theme.OrNullIfEmpty,
        layout.PrimaryModuleStandard?.ShortName,
        layout.PrimaryModuleStandard?.Scale?.ShortName,
        layout.FirstYear,
        layout.LastYear,
        layout.Details.OrNullIfEmpty,
        layout.OrganisingGroup?.FullName,
        layout.IsRegistrationPermitted,
        layout.IsRegistrationPermitted ? DateOnly.FromDateTime(layout.RegistrationOpeningDate) : null,
        layout.IsRegistrationPermitted ? DateOnly.FromDateTime(layout.RegistrationClosingDate) : null,
        layout.IsRegistrationPermitted ? DateOnly.FromDateTime(layout.ModuleRegistrationClosingDate()) : null,
        layout.MaxNumberOfParticipants,
        participants);

    private static VenueSummary Venue(Locality venue, IReadOnlyDictionary<int, int> upcomingMeetings, CultureInfo culture) => new(
        venue.Id,
        venue.Name,
        venue.StreetAddress.OrNullIfEmpty,
        venue.PostalCode.OrNullIfEmpty,
        venue.PostalName,
        venue.NearCityName.OrNullIfEmpty,
        venue.Country?.IsoCode?.ToUpperInvariant(),
        venue.Latitude,
        venue.Longitude,
        venue.Description.InLanguage(culture),
        upcomingMeetings.GetValueOrDefault(venue.Id));

    private static bool IsInCountry(Meeting meeting, string country) =>
        country.Trim().Equals(meeting.OrganiserGroup?.Country?.IsoCode, StringComparison.OrdinalIgnoreCase) ||
        country.Trim().Equals(meeting.VenueLocality?.Country?.IsoCode, StringComparison.OrdinalIgnoreCase);

    // The text of a resource key in the language; the key itself when it has none.
    private static string Text(string key, CultureInfo culture) => AppTexts.Find(key, culture) ?? key;

    private static bool Contains(string? text, string value) => text?.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase) == true;

    #endregion
}

/// <summary>
/// A meeting: its type and status in the asked language, whether it is cancelled, its dates (and times for events other than module
/// meetings), the organiser, the organiser's country, city and venue name, the venue's id when it is a registered meeting venue, and
/// the scales of its layouts; and, in a search by theme, why it was found.
/// </summary>
public sealed record MeetingSummary(
    int Id, string Name, string Type, string Status, bool IsCancelled, DateOnly StartDate, DateOnly EndDate, TimeOnly? StartTime, TimeOnly? EndTime,
    string Organiser, string? Country, string? City, string? VenueName, int? VenueId, IReadOnlyList<string> Scales,
    ThemeMatch? ThemeMatch = null);

/// <summary>The meetings found, at most as many as asked for, and how many were found in all.</summary>
public sealed record MeetingSearchResult(int Total, IReadOnlyList<MeetingSummary> Meetings);

/// <summary>
/// A meeting with its texts (Markdown), its link to more information (which may require signing in where it leads), the latest
/// arrival and earliest departure with modules, its venue, its layouts, and what its external page says about the theme.
/// </summary>
public sealed record MeetingDetails(
    MeetingSummary Meeting, string? Details, string? Accommodation, string? Food, string? MoreInformationLink,
    TimeOnly? LatestArrivalWithModules, TimeOnly? EarliestDepartureWithModules, VenueSummary? Venue, IReadOnlyList<LayoutSummary> Layouts,
    ExternalMeetingText? ExternalPage);

/// <summary>
/// What an external page says about a meeting's theme (Markdown), in the language of the page and without contact details, where it is
/// and when it was read.
/// </summary>
public sealed record ExternalMeetingText(string Text, string Address, DateTimeOffset FetchedAt);

/// <summary>
/// A layout at a meeting: its name, theme, module standard and scale, the years it shows (none for no limit), details (Markdown), the
/// organising group, whether one registers for it, when registration opens and closes (also for modules), the highest number of
/// participants, and how many have registered.
/// </summary>
public sealed record LayoutSummary(
    int Id, string? Name, string? Theme, string? Standard, string? Scale, short? FirstYear, short? LastYear, string? Details, string? OrganisingGroup,
    bool IsRegistrationPermitted, DateOnly? RegistrationOpens, DateOnly? RegistrationCloses, DateOnly? ModuleRegistrationCloses, int? MaxParticipants, int Participants);

/// <summary>
/// A meeting venue: its address, a better known city nearby when the postal name doesn't tell where it is, position (WGS 84 degrees),
/// description (in the language asked for, when written in several) and number of upcoming meetings.
/// </summary>
public sealed record VenueSummary(
    int Id, string Name, string? StreetAddress, string? PostalCode, string PostalName, string? NearCity, string? Country, decimal? Latitude, decimal? Longitude,
    string? Description, int UpcomingMeetings);

/// <summary>The venues found, at most as many as asked for, and how many were found in all.</summary>
public sealed record VenueSearchResult(int Total, IReadOnlyList<VenueSummary> Venues);