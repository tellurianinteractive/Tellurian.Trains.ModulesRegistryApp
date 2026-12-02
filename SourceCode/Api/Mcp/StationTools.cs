using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for stations, external stations, freight customers and their cargo (<see cref="StationSummaryService"/>).</summary>
[McpServerToolType]
public sealed class StationTools(StationSummaryService summaries)
{
    private const string LanguageDescription = "Two-letter language code for the texts: en, de, da, sv or nb. English when left out.";
    private const string CountryDescription = "Two-letter country code, such as SE, DK or DE. All countries when left out.";
    private const string YearDescription = "A year, such as 1965: only what existed then.";

    [McpServerTool(Name = "find_cargo_customers", Title = "Find freight customers by cargo", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Finds the freight customers that send or receive a kind of cargo: customers at stations on the modules, and at external stations " +
        "(real stations outside the layout). Name the cargo with a cargo type id from search_cargo_types, or with words and NHM codes as in " +
        "search_cargo_types (so 'coal' or nhmCodes '44' work). Each customer has its station, region and country, and the matching cargo with " +
        "quantity, unit, operating days, wagon class and years. Use it to find senders for what a customer receives, and the other way round.")]
    public async Task<FreightCustomerSearchResult> FindCargoCustomersAsync(
        [Description("A cargo type id from search_cargo_types.")] int? cargoTypeId = null,
        [Description("Words for the cargo, in any language, as in search_cargo_types.")] string? cargoQuery = null,
        [Description("NHM codes or their beginnings, comma separated, such as '27' or '72,73'.")] string? nhmCodes = null,
        [Description("'sends' for customers that send the cargo, 'receives' for those that receive it. Both when left out.")] string? direction = null,
        [Description(CountryDescription)] string? country = null,
        [Description(YearDescription)] int? year = null,
        [Description("False to leave out customers at external stations. Default true.")] bool includeExternal = true,
        [Description(LanguageDescription)] string? language = null,
        [Description("The highest number of customers to return, 1 to 200. Default 50.")] int limit = 50) =>
        await summaries.FindCargoCustomersAsync(cargoTypeId, cargoQuery, nhmCodes, Sending(direction), country, year, includeExternal, language, Math.Clamp(limit, 1, 200));

    [McpServerTool(Name = "search_stations", Title = "Search stations", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the stations on the modules in the Module Registry, by name or signature, country, region, scale and features. Returns each " +
        "station's signature, region, country, the scale and standard of its module, its features, and its number of tracks and freight " +
        "customers. Read a station's tracks, customers and instructions with get_station.")]
    public Task<StationSearchResult> SearchStationsAsync(
        [Description("Part of the station's name or signature.")] string? query = null,
        [Description(CountryDescription)] string? country = null,
        [Description("Part of the region's name.")] string? region = null,
        [Description("A scale's short name, such as H0 or N.")] string? scale = null,
        [Description("True for only harbours, false for none.")] bool? isHarbour = null,
        [Description("True for only junctions, false for none.")] bool? isJunction = null,
        [Description("True for only terminus stations, false for none.")] bool? isTerminus = null,
        [Description("True for only industrial areas, false for none.")] bool? isIndustrialArea = null,
        [Description("True for only shadow (hidden) stations, false for none.")] bool? isShadow = null,
        [Description("True for only stations with a turntable, false for none.")] bool? hasTurntable = null,
        [Description("True for only stations with freight customers, false for only those without.")] bool? hasCargoCustomers = null,
        [Description("The highest number of stations to return, 1 to 200. Default 50.")] int limit = 50) =>
        summaries.SearchStationsAsync(query, country, region, scale,
            new StationFeatureFilter(isShadow, isTerminus, isJunction, isHarbour, isIndustrialArea, hasTurntable, hasCargoCustomers),
            Math.Clamp(limit, 1, 200));

    [McpServerTool(Name = "get_station", Title = "Read a station", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "A station with its tracks (length in metres, platform, speed limit, use), its freight customers with the cargo they send and receive, " +
        "and its operating instructions.")]
    public async Task<StationDetails> GetStationAsync(
        [Description("The station id, from search_stations or find_cargo_customers.")] int stationId,
        [Description(LanguageDescription)] string? language = null) =>
        await summaries.FindStationAsync(stationId, language)
            ?? throw new McpException($"There is no station {stationId}. Use search_stations to find stations.");

    [McpServerTool(Name = "search_external_stations", Title = "Search external stations", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the external stations: real stations outside the layout, with real freight customers, that cargo is sent to and from. " +
        "Search by name, signature or international name, country, region and a year it was open. Read one's customers with get_external_station.")]
    public Task<ExternalStationSearchResult> SearchExternalStationsAsync(
        [Description("Part of the name, signature or international name.")] string? query = null,
        [Description(CountryDescription)] string? country = null,
        [Description("Part of the region's name.")] string? region = null,
        [Description(YearDescription)] int? year = null,
        [Description("The highest number of external stations to return, 1 to 200. Default 50.")] int limit = 50) =>
        summaries.SearchExternalStationsAsync(query, country, region, year, Math.Clamp(limit, 1, 200));

    [McpServerTool(Name = "get_external_station", Title = "Read an external station", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("An external station with its note and its freight customers with the cargo they send and receive.")]
    public async Task<ExternalStationDetails> GetExternalStationAsync(
        [Description("The external station id, from search_external_stations or find_cargo_customers.")] int externalStationId,
        [Description(LanguageDescription)] string? language = null) =>
        await summaries.FindExternalStationAsync(externalStationId, language)
            ?? throw new McpException($"There is no external station {externalStationId}. Use search_external_stations to find them.");

    private static bool? Sending(string? direction) => direction?.Trim().ToLowerInvariant() switch
    {
        null or "" => null,
        "sends" or "send" => true,
        "receives" or "receive" => false,
        _ => throw new McpException($"The direction '{direction}' is unknown: use 'sends' or 'receives', or leave it out."),
    };
}