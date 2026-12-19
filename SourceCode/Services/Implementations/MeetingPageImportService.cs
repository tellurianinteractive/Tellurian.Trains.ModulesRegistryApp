using ModulesRegistry.Services.MeetingPages;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Reads the pages that the meetings' links lead to, on the sites there is a reader for (<see cref="IMeetingPageReader"/>), and keeps
/// what they say about the theme (<see cref="MeetingPage"/>), so meetings can be found by it (<see cref="MeetingSummaryService"/>).
/// </summary>
/// <remarks>
/// Only upcoming meetings that aren't cancelled or internal to the organising group. A page that can't be read keeps its earlier text
/// as long as the meeting has the same link. Email addresses and phone numbers are removed (<see cref="ContactDetails"/>).
/// </remarks>
public sealed class MeetingPageImportService(
    IDbContextFactory<ModulesDbContext> factory, IHttpClientFactory httpClientFactory, IEnumerable<IMeetingPageReader> readers, TimeProvider timeProvider)
{
    public const int TextMaxLength = 20_000;
    /// <summary>A site that fails to answer this many times in a row is left until the next night.</summary>
    internal const int MaxFailuresInARow = 3;

    /// <summary>The pause between two pages, so the sites aren't loaded.</summary>
    internal TimeSpan Pause { get; init; } = TimeSpan.FromMilliseconds(500);

    public async Task<MeetingPageImportResult> ImportAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var today = now.UtcDateTime.Date;
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var meetings = await dbContext.Meetings.AsNoTracking()
            .Where(m => m.EndDate >= today && !m.IsOrganiserInternal && m.Status != (int)MeetingStatus.Canceled)
            .OrderBy(m => m.StartDate)
            .Select(m => new { m.Id, m.ExternalLink })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var ids = meetings.Select(m => m.Id).ToList();
        var pages = await dbContext.MeetingPages.Where(p => ids.Contains(p.MeetingId)).ToDictionaryAsync(p => p.MeetingId, cancellationToken).ConfigureAwait(false);
        var client = httpClientFactory.CreateClient(IMeetingPageReader.HttpClientName);
        Dictionary<string, int> failuresInARow = [with(StringComparer.OrdinalIgnoreCase)];
        var result = new MeetingPageImportResult();
        foreach (var meeting in meetings)
        {
            var link = meeting.ExternalLink?.Trim() ?? string.Empty;
            var page = pages.GetValueOrDefault(meeting.Id);
            if (page is not null && page.Address != link)
            {
                // The text of another page: gone also when the new one can't be read.
                dbContext.MeetingPages.Remove(page);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                page = null;
            }
            if (link.Length > MeetingPageExtensions.AddressMaxLength || Address(link) is not { } address || readers.FirstOrDefault(r => r.CanRead(address)) is not { } reader) continue;
            if (failuresInARow.GetValueOrDefault(address.Host) >= MaxFailuresInARow)
            {
                result.Failed++;
                continue;
            }
            if (result.Read + result.Failed > 0) await Task.Delay(Pause, timeProvider, cancellationToken).ConfigureAwait(false);

            var (html, isAnswered) = await FetchAsync(client, address, cancellationToken).ConfigureAwait(false);
            failuresInARow[address.Host] = isAnswered ? 0 : failuresInARow.GetValueOrDefault(address.Host) + 1;
            var text = html is null ? null : reader.Read(html, address)?.WithoutContactDetails;
            if (text.IsEmpty)
            {
                result.Failed++;
                continue;
            }
            if (page is null)
            {
                page = new MeetingPage { MeetingId = meeting.Id, Address = link, Text = string.Empty };
                dbContext.MeetingPages.Add(page);
            }
            page.Text = text!.Truncated(TextMaxLength);
            page.FetchedAt = now;
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            result.Read++;
        }
        return result;
    }

    // Always https on its standard port, whatever the link says.
    private static Uri? Address(string link) =>
        Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) ?
            new UriBuilder(uri) { Scheme = Uri.UriSchemeHttps, Port = -1, UserName = string.Empty, Password = string.Empty }.Uri :
            null;

    private static async Task<(string? Html, bool IsAnswered)> FetchAsync(HttpClient client, Uri address, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(address, cancellationToken).ConfigureAwait(false);
            return (response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false) : null, (int)response.StatusCode < 500);
        }
        catch (HttpRequestException)
        {
            return (null, false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, false); // The site took too long.
        }
    }
}

/// <summary>What <see cref="MeetingPageImportService.ImportAsync"/> did, for the log.</summary>
public sealed class MeetingPageImportResult
{
    public int Read { get; set; }
    /// <summary>Pages that couldn't be fetched, or that weren't built as their reader expects.</summary>
    public int Failed { get; set; }

    public override string ToString() => $"{Read} pages read, {Failed} failed";
}