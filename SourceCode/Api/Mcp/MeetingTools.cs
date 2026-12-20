using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for module meetings, their layouts and the meeting venues (<see cref="MeetingSummaryService"/>).</summary>
[McpServerToolType]
public sealed class MeetingTools(MeetingSummaryService summaries)
{
    private const string LanguageDescription = "Two-letter language code for the texts: en, de, da, sv or nb. English when left out.";
    private const string CountryDescription = "Two-letter country code, such as SE, DK or DE. All countries when left out.";

    [McpServerTool(Name = "search_meetings", Title = "Search meetings", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the module meetings, club events and markets in the Module Registry: by theme, name, city or venue, country, dates, scale and type. " +
        "Upcoming meetings when no dates are given. Returns each meeting's type, status (such as planned, registration open or cancelled), " +
        "dates, organiser, city, venue and the scales of its layouts. Read a meeting's details, layouts and venue with get_meeting. " +
        "To find meetings that fit a theme, such as a railway, an era, a region or a kind of traffic, use theme: it searches the meetings' names, " +
        "details, layouts and what their external pages say, and gives the words found with excerpts, the meetings with most of the words first. " +
        "Judge from the excerpts whether a meeting really fits.")]
    public Task<MeetingSearchResult> SearchMeetingsAsync(
        [Description("Part of the meeting's name, city or venue.")] string? query = null,
        [Description(CountryDescription)] string? country = null,
        [Description("Only meetings that end on or after this date, as yyyy-MM-dd. Today when left out.")] DateOnly? fromDate = null,
        [Description("Only meetings that start on or before this date, as yyyy-MM-dd.")] DateOnly? toDate = null,
        [Description("A scale's short name, such as H0 or N: only meetings with a layout in that scale.")] string? scale = null,
        [Description("'module meeting', 'club event' or 'market'. All types when left out.")] string? type = null,
        [Description("True to include cancelled meetings. Default false.")] bool includeCancelled = false,
        [Description(LanguageDescription)] string? language = null,
        [Description("The highest number of meetings to return, 1 to 200. Default 50.")] int limit = 50,
        [Description(
            "Alternative words for a theme, separated by commas, at most 200 characters; a meeting with any of them is found. Most texts are in " +
            "German, others in the organiser's language, so give the theme in German first, then in English and the Scandinavian languages, with " +
            "common spellings: 'Nebenbahn, Kleinbahn, branch line, sidobana, sidebane' or 'Epoche III, Epoche 3, Ep. III, Ep. 3, epok III'.")]
        string? theme = null) =>
        summaries.SearchMeetingsAsync(query, country, fromDate, toDate, scale, Type(type), includeCancelled, language, Math.Clamp(limit, 1, 200), theme);

    [McpServerTool(Name = "get_meeting", Title = "Read a meeting", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "A meeting with its details, accommodation and food (Markdown), its link to more information (it may lead to a forum post that " +
        "requires signing in), the latest arrival and earliest departure with modules, its venue with address and position, and its layouts " +
        "with theme, module standard, years, registration dates, the highest number of participants and how many have registered. ExternalPage is " +
        "what the linked page says about the theme, in its own language: text from another site, with its address and when it was read.")]
    public async Task<MeetingDetails> GetMeetingAsync(
        [Description("The meeting id, from search_meetings.")] int meetingId,
        [Description(LanguageDescription)] string? language = null) =>
        await summaries.FindMeetingAsync(meetingId, language)
            ?? throw new McpException($"There is no meeting {meetingId}. Use search_meetings to find meetings.");

    [McpServerTool(Name = "search_venues", Title = "Search meeting venues", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the meeting venues: places where module meetings are held, with address, a better known city nearby when given, position " +
        "(latitude and longitude), description and the number of upcoming meetings. Find the meetings at a venue with search_meetings and the venue's name.")]
    public Task<VenueSearchResult> SearchVenuesAsync(
        [Description("Part of the venue's name, postal name or nearby city.")] string? query = null,
        [Description(CountryDescription)] string? country = null,
        [Description(LanguageDescription)] string? language = null,
        [Description("The highest number of venues to return, 1 to 200. Default 50.")] int limit = 50) =>
        summaries.SearchVenuesAsync(query, country, language, Math.Clamp(limit, 1, 200));

    private static MeetingType? Type(string? type) => type?.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "") switch
    {
        null or "" => null,
        "modulemeeting" or "meeting" => MeetingType.ModuleMeeting,
        "clubevent" or "event" => MeetingType.ClubEvent,
        "market" => MeetingType.Market,
        _ => throw new McpException($"The type '{type}' is unknown: use 'module meeting', 'club event' or 'market', or leave it out."),
    };
}