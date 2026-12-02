using System.ComponentModel;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for cargo types and the NHM goods classification (<see cref="CargoSummaryService"/>).</summary>
[McpServerToolType]
public sealed class CargoTools(CargoSummaryService summaries)
{
    private const string LanguageDescription = "Two-letter language code for the names: en, de, da, sv or nb. English when left out.";

    [McpServerTool(Name = "list_cargo_groups", Title = "List cargo groups", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Lists the groups of the NHM goods classification that the Module Registry's cargo types belong to: the chapters (two digits, " +
        "such as 27 for mineral fuels including coal, 44 for wood, 72 for iron and steel), or with a chapter its headings (four digits), " +
        "with the number of cargo types in each. Use it to find the NHM codes of a general kind of goods, then search_cargo_types with nhmCodes.")]
    public Task<IReadOnlyList<NhmGroupSummary>> ListCargoGroupsAsync(
        [Description("A chapter's two digits, such as 44, to list its headings. The chapters when left out.")] string? chapter = null,
        [Description(LanguageDescription)] string? language = null,
        [Description("True to also list groups without cargo types in the Registry. Default false.")] bool includeEmpty = false) =>
        summaries.GroupsAsync(chapter, language, includeEmpty);

    [McpServerTool(Name = "search_cargo_types", Title = "Search cargo types", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the cargo types that freight customers in the Module Registry can send and receive. A word matches a cargo type's name " +
        "in any language, and the names of its NHM chapter and heading, so 'coal' or 'wood' also finds cargo types of that kind; those " +
        "with the words in their own names come first. Returns each cargo type's name, NHM code, chapter and heading, usual wagon classes, " +
        "whether it is express goods or needs cooling, and the years it existed, with the total number found.")]
    public Task<CargoTypeSearchResult> SearchCargoTypesAsync(
        [Description("Words that must all match, in any language, such as 'coal' or 'Schnittholz'. All cargo types when left out.")] string? query = null,
        [Description("NHM codes or their beginnings, comma separated, such as '44' or '72,73,7408': only cargo types whose code starts with one of them.")] string? nhmCodes = null,
        [Description("A year, such as 1965: only cargo types that existed then.")] int? year = null,
        [Description(LanguageDescription)] string? language = null,
        [Description("The highest number of cargo types to return, 1 to 200. Default 50.")] int limit = 50) =>
        summaries.CargoTypesAsync(query, nhmCodes, year, language, Math.Clamp(limit, 1, 200));
}