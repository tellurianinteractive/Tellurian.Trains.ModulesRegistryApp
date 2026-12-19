namespace ModulesRegistry.Services.MeetingPages;

/// <summary>
/// Reads what an external site's page says about a meeting's theme. Each site has its own implementation, registered as scoped; only
/// pages that a reader can read are ever fetched, so the links users write can't make the server call other addresses.
/// </summary>
public interface IMeetingPageReader
{
    public const string HttpClientName = "MeetingPages";

    bool CanRead(Uri address);

    /// <summary>
    /// What the page says about the meeting, as Markdown (<see cref="HtmlMarkdown"/>), without travel, accommodation and contact
    /// information where the site tells them apart; null when the page doesn't have it where expected.
    /// </summary>
    string? Read(string html, Uri address);
}