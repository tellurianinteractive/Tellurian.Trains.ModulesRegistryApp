using System.ComponentModel;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for modules (<see cref="ModuleSummaryService"/>).</summary>
[McpServerToolType]
public sealed class ModuleTools(ModuleSummaryService summaries)
{
    [McpServerTool(Name = "search_modules", Title = "Search modules", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the modules in the Module Registry, by name, configuration or station, the country of the owners, scale, standard, " +
        "whether they have a station, number of through tracks and a year they represent. Returns each module's scale, standard, the " +
        "countries of its owners, theme, years, length and geometry in millimetres and degrees, features, station and exits with their " +
        "end profiles. Owners are never shown. Read a module's station with get_station.")]
    public Task<ModuleSearchResult> SearchModulesAsync(
        [Description("Part of the module's name or configuration, or of its station's name or signature.")] string? query = null,
        [Description("Two-letter country code of an owner, such as SE, DK or DE. All countries when left out.")] string? country = null,
        [Description("A scale's short name, such as H0 or N (1:160).")] string? scale = null,
        [Description("Part of the standard's short name, such as FREMO/N-RE.")] string? standard = null,
        [Description("True for only modules that belong to a station, false for only those that don't.")] bool? hasStation = null,
        [Description("The number of through tracks, such as 1 or 2.")] int? throughTracks = null,
        [Description("A year, such as 1965: only modules that represent it.")] int? year = null,
        [Description("The highest number of modules to return, 1 to 200. Default 50.")] int limit = 50) =>
        summaries.SearchModulesAsync(query, country, scale, standard, hasStation, throughTracks, year, Math.Clamp(limit, 1, 200));
}