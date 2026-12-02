using System.ComponentModel;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for module standards and end profiles (<see cref="ModuleStandardSummaryService"/>).</summary>
[McpServerToolType]
public sealed class StandardTools(ModuleStandardSummaryService summaries)
{
    [McpServerTool(Name = "list_module_standards", Title = "List module standards", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Lists the module standards that modules and meeting layouts follow, with scale, track system, accepted wheelsets and couplings, " +
        "main theme, the standard each extends, the country a national standard applies in (none for an international standard), " +
        "a link to the standard's document, and the end profiles it defines.")]
    public Task<IReadOnlyList<ModuleStandardSummary>> ListModuleStandardsAsync(
        [Description("A scale's short name, such as H0, TT or N. All scales when left out.")] string? scale = null,
        [Description("Two-letter country code, such as SE or DE: only the international standards and that country's national ones. All when left out.")] string? country = null,
        [Description("Two-letter language code for the texts: en, de, da, sv or nb. English when left out.")] string? language = null) =>
        summaries.StandardsAsync(scale, country, language);

    [McpServerTool(Name = "list_end_profiles", Title = "List end profiles", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Lists the module end profiles (the shape of a module's end, which decides which modules can be connected), with scale, " +
        "width in millimetres, the standard that defines it, and whether the Registry has a drawing of it (made with Module Draw) and a PDF.")]
    public Task<IReadOnlyList<EndProfileSummary>> ListEndProfilesAsync(
        [Description("A scale's short name, such as H0, TT or N. All scales when left out.")] string? scale = null,
        [Description("A standard's short name, from list_module_standards: only the end profiles it defines. All when left out.")] string? standard = null,
        [Description("True for only end profiles with a drawing, false for only those without. All when left out.")] bool? hasDrawing = null) =>
        summaries.EndProfilesAsync(scale, standard, hasDrawing);
}