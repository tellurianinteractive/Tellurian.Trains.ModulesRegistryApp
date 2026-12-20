using ModulesRegistry.Services.MeetingCalendars;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Brings the meetings of an external calendar (<see cref="IMeetingCalendar"/>) into the Registry, so that each is there once:
/// <list type="bullet">
/// <item>A meeting already imported or linked (<see cref="Meeting.ExternalUid"/>) is left as it is, except that it is cancelled
/// when the calendar has cancelled it, and approved when the calendar has approved it (never the other way), and that its link to the
/// calendar's site is renewed when the calendar has another one, since links change there and then no longer work.</item>
/// <item>A meeting already in the Registry (<see cref="ExternalMeetingMatching"/>) gets the calendar's id, and its status as above.</item>
/// <item>Any other meeting is added, approved or planned as in the calendar, organised by the FREMO group of its country, which is
/// created when the country has none. A cancelled one, or one whose country is unknown or not in the Registry, is not added.</item>
/// </list>
/// Only meetings that end today or later are considered.
/// </summary>
public sealed class MeetingImportService(IDbContextFactory<ModulesDbContext> factory)
{
    public const int FremoGroupDomainId = 1;
    public const string FremoShortName = "FREMO";
    public const string NewGroupCategory = "Community";
    private const int CityNameMaxLength = 50;
    private const int VenueNameMaxLength = 50;
    private const int GroupFullNameMaxLength = 50;
    private const int DetailsMaxLength = 2000;
    private const string Ellipsis = "...";

    public static string CountryGroupShortName(string countryCode) => $"{FremoShortName}/{countryCode.ToUpperInvariant()}";

    public async Task<MeetingImportResult> ImportAsync(IReadOnlyList<ExternalMeeting> meetings, DateOnly today, CancellationToken cancellationToken = default)
    {
        var upcoming = meetings.Where(m => m.EndDate >= today).OrderBy(m => m.StartDate).ToList();
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var from = today.ToDateTime(TimeOnly.MinValue);
        var uids = upcoming.Select(m => m.Uid).ToList();
        var registered = await dbContext.Meetings
            .Include(m => m.OrganiserGroup).ThenInclude(g => g.Country)
            .Include(m => m.VenueLocality)
            .Where(m => m.EndDate >= from || (m.ExternalUid != null && uids.Contains(m.ExternalUid)))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var countries = await dbContext.Countries.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var groups = await dbContext.Groups.Where(g => g.GroupDomainId == FremoGroupDomainId).ToListAsync(cancellationToken).ConfigureAwait(false);

        var result = new MeetingImportResult();
        foreach (var external in upcoming)
        {
            var meeting = registered.SingleOrDefault(m => m.ExternalUid == external.Uid) ??
                registered.FirstOrDefault(m => m.ExternalUid is null && external.IsSameMeetingAs(m));
            if (meeting is not null)
            {
                if (meeting.ExternalUid is null)
                {
                    meeting.ExternalUid = external.Uid;
                    result.Linked++;
                }
                if (external.IsCancelled && meeting.Status != (int)MeetingStatus.Canceled)
                {
                    meeting.Status = (int)MeetingStatus.Canceled;
                    result.Cancelled++;
                }
                else if (external.IsApproved && meeting.Status < (int)MeetingStatus.Approved)
                {
                    meeting.Status = (int)MeetingStatus.Approved;
                    result.Approved++;
                }
                if (HasNewLink(external, meeting))
                {
                    meeting.ExternalLink = external.Link;
                    result.LinksRenewed++;
                }
                continue;
            }
            if (external.IsCancelled) continue;
            var country = countries.FirstOrDefault(c => external.CountryCode.HasValue && external.CountryCode.EqualsCaseInsensitive(c.IsoCode?.Trim()));
            if (country is null)
            {
                result.WithoutCountry++;
                continue;
            }
            var added = NewMeeting(external, OrganiserGroup(country));
            dbContext.Meetings.Add(added);
            registered.Add(added);
            result.Added++;
        }
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return result;

        // The country's FREMO group: short name FREMO/xx, else FREMO (Germany); created when the country has none.
        Group OrganiserGroup(Country country)
        {
            var countryCode = country.IsoCode.Trim();
            var group =
                groups.FirstOrDefault(g => g.CountryId == country.Id && g.ShortName.EqualsCaseInsensitive(CountryGroupShortName(countryCode))) ??
                groups.FirstOrDefault(g => g.CountryId == country.Id && g.ShortName.EqualsCaseInsensitive(FremoShortName));
            if (group is not null) return group;
            group = new Group
            {
                CountryId = country.Id,
                FullName = $"{FremoShortName} {country.EnglishName}".Truncated(GroupFullNameMaxLength),
                ShortName = CountryGroupShortName(countryCode),
                Category = NewGroupCategory,
                GroupDomainId = FremoGroupDomainId,
            };
            dbContext.Groups.Add(group);
            groups.Add(group);
            result.CreatedGroups.Add(countryCode);
            return group;
        }
    }

    // Only a link to the same part of the same site (https://www.fremo-net.eu/treffen/...) is renewed: any other the organiser has chosen.
    private static bool HasNewLink(ExternalMeeting external, Meeting meeting) =>
        external.IsLinkToMeeting && external.Link != meeting.ExternalLink?.Trim() &&
        Uri.TryCreate(external.Link, UriKind.Absolute, out var link) && Uri.TryCreate(meeting.ExternalLink?.Trim(), UriKind.Absolute, out var current) &&
        link.Host.EqualsCaseInsensitive(current.Host) && link.Segments.Length > 2 && current.Segments.Length > 2 && link.Segments[1] == current.Segments[1];

    // Corrected as a meeting saved in the app: the name without city, venue, dates and scales (MeetingNameCorrection); the scales are
    // the calendar's and those taken out of the name. A name still too long is cut at a word, and then also given in full first in the
    // details.
    private static Meeting NewMeeting(ExternalMeeting external, Group organiser)
    {
        var meeting = new Meeting
        {
            OrganiserGroup = organiser,
            GroupDomainId = FremoGroupDomainId,
            Name = external.Name,
            CityName = external.CityName.Truncated(CityNameMaxLength),
            VenueName = external.VenueName?.Truncated(VenueNameMaxLength),
            StartDate = external.StartDate.ToDateTime(TimeOnly.MinValue),
            EndDate = external.EndDate.ToDateTime(TimeOnly.MinValue),
            Status = (int)(external.IsApproved ? MeetingStatus.Approved : MeetingStatus.Planned),
            MeetingType = (int)MeetingType.ModuleMeeting,
            Details = external.Details,
            ExternalLink = external.Link,
            ExternalUid = external.Uid,
        };
        meeting.AddScales(external.Scales);
        meeting.CorrectInput();
        if (meeting.Name.Length > Meeting.NameMaxLength)
        {
            meeting.Details = meeting.Details.HasValue ? $"{meeting.Name}\n\n{meeting.Details}" : meeting.Name;
            meeting.Name = meeting.Name.Truncated(Meeting.NameMaxLength - Ellipsis.Length, ellipsis: true);
        }
        meeting.Details = meeting.Details?.Truncated(DetailsMaxLength);
        return meeting;
    }
}

/// <summary>What <see cref="MeetingImportService.ImportAsync"/> did, for the log.</summary>
public sealed class MeetingImportResult
{
    public int Added { get; set; }
    /// <summary>Meetings already in the Registry that got the calendar's id.</summary>
    public int Linked { get; set; }
    public int Cancelled { get; set; }
    /// <summary>Meetings already in the Registry that the calendar has approved since.</summary>
    public int Approved { get; set; }
    /// <summary>Meetings already in the Registry whose link to the calendar's site has changed there.</summary>
    public int LinksRenewed { get; set; }
    /// <summary>Meetings not added since their country is unknown or not in the Registry.</summary>
    public int WithoutCountry { get; set; }
    /// <summary>The countries whose FREMO group was created.</summary>
    public List<string> CreatedGroups { get; } = [];

    public override string ToString() =>
        $"{Added} added, {Linked} linked, {Cancelled} cancelled, {Approved} approved, {WithoutCountry} without country{(LinksRenewed > 0 ? $", {LinksRenewed} links renewed" : string.Empty)}{(CreatedGroups.Count > 0 ? $", groups created for {string.Join(", ", CreatedGroups)}" : string.Empty)}";
}
