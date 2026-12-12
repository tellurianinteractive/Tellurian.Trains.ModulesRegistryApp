using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>The MCP tools for the Registry's public help texts and articles (<see cref="ContentSearchService"/>).</summary>
[McpServerToolType]
public sealed class ContentTools(ContentSearchService contentSearch)
{
    private const string LanguageDescription = "Two-letter language code: en, de, da, sv or nb. English when left out, or for another language.";

    [McpServerTool(Name = "list_content_pages", Title = "List help pages", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the Module Registry's help texts and articles, with the id and title of each page. Read a page with get_content_page.")]
    public Task<IReadOnlyList<ContentPageInfo>> ListContentPagesAsync([Description(LanguageDescription)] string? language = null) =>
        contentSearch.PagesAsync(language);

    [McpServerTool(Name = "search_content", Title = "Search help pages", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Searches the Module Registry's help texts and articles, for example about registering modules, stations, freight customers, " +
        "waybills or module meetings. Returns the matching sections, best first, with the page id, the section heading and an excerpt. " +
        "Use the few words that matter, such as 'register module meeting', and read the whole page with get_content_page before answering: the excerpt is only a part. " +
        "Some pages exist only in English and are then not found by words in another language: when nothing fits, search again with English words and the language en.")]
    public Task<IReadOnlyList<ContentSearchHit>> SearchContentAsync(
        [Description("Words to search for, in the same language as the language parameter.")] string query,
        [Description(LanguageDescription)] string? language = null,
        [Description("The highest number of sections to return, 1 to 25. Default 10.")] int limit = 10) =>
        contentSearch.SearchAsync(query, language, Math.Clamp(limit, 1, 25));

    [McpServerTool(Name = "get_content_page", Title = "Read a help page", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("A help text or article of the Module Registry as Markdown, in English when it has no translation.")]
    public async Task<ContentPage> GetContentPageAsync(
        [Description("The page id, such as Articles/FAQ, from list_content_pages or search_content.")] string pageId,
        [Description(LanguageDescription)] string? language = null) =>
        await contentSearch.FindPageAsync(pageId, language)
            ?? throw new McpException($"There is no page '{pageId}'. Use list_content_pages to see the pages.");
}