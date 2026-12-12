using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModulesRegistry.Api;
using ModulesRegistry.Api.Mcp;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.AppTests.Api;

/// <summary>
/// Runs the real MCP server (<c>/mcp</c>) and its API key authentication in a test server, with an MCP client, fake API keys and
/// content files in a temporary folder. Every tool must be read only.
/// </summary>
[TestClass]
public sealed class McpServerTests
{
    private const string ValidKey = "valid-key";
    private const int KeyUserId = 42;
    private const string InitializeRequest =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"test","version":"1.0"}}}""";

    private static readonly string[] ExpectedTools = ["add_cargo_type", "check_cargo_type_name", "find_cargo_customers", "get_content_page", "get_external_station", "get_meeting", "get_station", "list_cargo_groups", "list_content_pages", "list_end_profiles", "list_module_standards", "search_cargo_types", "search_content", "search_external_stations", "search_meetings", "search_modules", "search_stations", "search_venues"];

    private DirectoryInfo _content = null!;
    private FakeApiCallerBlocks _blocks = null!;
    private FakeLogCollector _logs = null!;
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _content = Directory.CreateTempSubdirectory("McpServerTests");
        Directory.CreateDirectory(Path.Combine(_content.FullName, "Articles"));
        File.WriteAllText(Path.Combine(_content.FullName, "Articles", "FAQ.md"), "# Frequently asked questions\n## Waybills\nWaybills are printed per station.");
        File.WriteAllText(Path.Combine(_content.FullName, "Articles", "FAQ.sv.md"), "# Vanliga frågor\n## Fraktsedlar\nFraktsedlar skrivs ut per station.");
        File.WriteAllText(Path.Combine(_content.FullName, "Invitation.md"), "# Invitation\nYou are invited by {0}.");

        _blocks = new FakeApiCallerBlocks();
        _logs = new FakeLogCollector();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(new FakeLoggerProvider(_logs));
        builder.Services.AddRegistryMcpServer();
        builder.Services.AddSingleton<IApiKeyValidator>(new FakeApiKeyValidator());
        builder.Services.AddSingleton<IApiCallerBlocks>(_blocks);
        builder.Services.AddSingleton(new ContentService(new NoHttpClientFactory(), _content.FullName));
        builder.Services.AddScoped<ContentSearchService>();
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<IDbContextFactory<ModulesDbContext>>(new DatabaseReachedFactory());
        builder.Services.AddScoped<CargoTypeAdditionService>();
        _app = builder.Build();
        _app.UseRateLimiter();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapRegistryMcpServer();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        _content.Delete(recursive: true);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("wrong-key")]
    public async Task WithoutValidApiKeyIsUnauthorized(string? apiKey)
    {
        using var request = InitializeMessage("/mcp");
        if (apiKey is not null) request.Headers.Add(ApiKeyFilter.HeaderName, apiKey);

        var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task ApiKeyInQueryStringIsNotAccepted()
    {
        // An address is written to logs, so the MCP server takes the key only in the header.
        using var request = InitializeMessage($"/mcp?{ApiKeyFilter.QueryParameterName}={ValidKey}");

        var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    [DataRow("Bearer")]
    [DataRow("bearer")]
    public async Task ApiKeyAsBearerTokenIsAccepted(string scheme)
    {
        using var request = InitializeMessage(RegistryMcpServer.Path);
        request.Headers.Authorization = new AuthenticationHeaderValue(scheme, ValidKey);

        var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow("Bearer", "wrong-key")]
    [DataRow("Basic", ValidKey)]
    public async Task OtherAuthorizationIsUnauthorized(string scheme, string parameter)
    {
        using var request = InitializeMessage(RegistryMcpServer.Path);
        request.Headers.Authorization = new AuthenticationHeaderValue(scheme, parameter);

        var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task BearerTokenHasTheLimitPerKey()
    {
        for (var i = 0; i < RegistryMcpServer.RequestsPerMinuteWithoutKey + 1; i++)
        {
            using var request = InitializeMessage(RegistryMcpServer.Path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidKey);
            Assert.AreEqual(HttpStatusCode.OK, (await _client.SendAsync(request)).StatusCode, $"Request {i + 1} is within the limit per key.");
        }
    }

    [TestMethod]
    public async Task ServerHasItsNameAndInstructions()
    {
        await using var client = await CreateClientAsync();

        Assert.AreEqual("module-registry", client.ServerInfo?.Name);
        Assert.Contains("FREMO", client.ServerInstructions ?? string.Empty);
        Assert.Contains("get_content_page", client.ServerInstructions ?? string.Empty, "How to answer questions about using the Registry.");
    }

    [TestMethod]
    public async Task EveryToolIsReadOnlyExceptTheWritingTools()
    {
        await using var client = await CreateClientAsync();

        var tools = await client.ListToolsAsync();

        CollectionAssert.AreEqual(ExpectedTools, tools.Select(t => t.Name).Order(StringComparer.Ordinal).ToArray());
        CollectionAssert.AreEqual(new[] { "add_cargo_type" }, RegistryMcpServer.WritingTools.ToArray(), "A new tool that writes needs a decision.");
        foreach (var tool in tools)
        {
            var annotations = tool.ProtocolTool.Annotations;
            var writes = RegistryMcpServer.WritingTools.Contains(tool.Name);
            Assert.AreEqual(!writes, annotations?.ReadOnlyHint, writes ? $"{tool.Name} writes." : $"{tool.Name} must be read only.");
            Assert.AreNotEqual(true, annotations?.DestructiveHint, $"{tool.Name} must not be destructive.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(tool.Description), $"{tool.Name} needs a description.");
        }
    }

    [TestMethod]
    public async Task SearchContentFindsSectionsInTheLanguage()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("search_content", new Dictionary<string, object?> { ["query"] = "fraktsedlar", ["language"] = "sv" });

        Assert.IsFalse(result.IsError ?? false);
        var text = Text(result);
        Assert.Contains("Articles/FAQ", text);
        Assert.Contains("Fraktsedlar", text);
    }

    [TestMethod]
    public async Task ListContentPagesHasOnlyPublicPages()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("list_content_pages", new Dictionary<string, object?>());

        var text = Text(result);
        Assert.Contains("Articles/FAQ", text);
        Assert.DoesNotContain("Invitation", text);
    }

    [TestMethod]
    public async Task GetContentPageReturnsMarkdown()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("get_content_page", new Dictionary<string, object?> { ["pageId"] = "Articles/FAQ" });

        Assert.IsFalse(result.IsError ?? false);
        Assert.Contains("Waybills are printed per station.", Text(result));
    }

    [TestMethod]
    [DataRow("Invitation")]
    [DataRow("Articles/Unknown")]
    public async Task PageThatIsNotPublicIsAnError(string pageId)
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("get_content_page", new Dictionary<string, object?> { ["pageId"] = pageId });

        Assert.IsTrue(result.IsError);
        Assert.DoesNotContain("invited", Text(result));
    }

    [TestMethod]
    public async Task AddressIsBlockedAfterTwoInvalidKeys()
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync("wrong-key")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync("another-wrong-key")).StatusCode);

        var response = await SendInitializeAsync("a-third-wrong-key");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Blocked until 2026-12-09 12:00 UTC", await response.Content.ReadAsStringAsync());
        var record = _logs.GetSnapshot().Single(r => r.Id.Id == SecurityLog.ApiCallerBlockedEventId);
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.DoesNotContain("wrong-key", record.Message);
    }

    [TestMethod]
    public async Task AddressIsBlockedAfterTwoCallsWithoutKey()
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync(null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync(null)).StatusCode);

        Assert.AreEqual(HttpStatusCode.Forbidden, (await SendInitializeAsync(null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await SendInitializeAsync(ValidKey)).StatusCode, "A valid key always works.");
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync(null)).StatusCode, "And lifts the block.");
    }

    [TestMethod]
    public async Task CallsWithValidKeyAreNotCounted()
    {
        await using var client = await CreateClientAsync();
        await client.ListToolsAsync();

        Assert.AreEqual(0, _blocks.InvalidKeys);
    }

    [TestMethod]
    public async Task TextArgumentOverTheLimitIsAnError()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("search_content", new Dictionary<string, object?> { ["query"] = new string('a', 201) });

        Assert.IsTrue(result.IsError);
        Assert.Contains("'query' is too long", Text(result));
    }

    [TestMethod]
    public async Task TextArgumentAtTheLimitIsAccepted()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("search_content", new Dictionary<string, object?> { ["query"] = new string('a', 200) });

        Assert.IsFalse(result.IsError ?? false);
    }

    [TestMethod]
    public async Task ArgumentThatIsNotASingleValueIsAnError()
    {
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("search_content", new Dictionary<string, object?> { ["query"] = new[] { "waybills" } });

        Assert.IsTrue(result.IsError);
    }

    [TestMethod]
    public async Task RequestBodyOverTheLimitIsRefused()
    {
        var padding = new string(' ', 70 * 1024);
        using var request = new HttpRequestMessage(HttpMethod.Post, RegistryMcpServer.Path)
        {
            Content = new StringContent(InitializeRequest.Insert(1, padding), Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        request.Headers.Add(ApiKeyFilter.HeaderName, ValidKey);

        var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [TestMethod]
    public async Task RequestWithValidKeyIsLoggedWithTheUserId()
    {
        await SendInitializeAsync(ValidKey);
        await SendInitializeAsync("wrong-key");

        var record = _logs.GetSnapshot().Single(r => r.Id.Id == SecurityLog.McpAuthenticatedEventId);
        Assert.AreEqual($"User {KeyUserId} called the MCP server with an API key", record.Message);
        var counted = _app.Services.GetRequiredService<UserActivityRecorder>().TakeRecorded().Single();
        Assert.AreEqual((KeyUserId, ModulesRegistry.Data.UserActivityKind.Mcp, 1), (counted.UserId, counted.Kind, counted.Count));
    }

    [TestMethod]
    public async Task RequestsOverTheLimitPerKeyAreTooManyWithRetryAfter()
    {
        for (var i = 0; i < RegistryMcpServer.RequestsPerMinutePerKey; i++)
            Assert.AreEqual(HttpStatusCode.OK, (await SendInitializeAsync(ValidKey)).StatusCode, $"Request {i + 1} is within the limit.");

        var response = await SendInitializeAsync(ValidKey);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.IsTrue(response.Headers.RetryAfter?.Delta > TimeSpan.Zero, "Retry-After in seconds.");
        var record = _logs.GetSnapshot().Single(r => r.Id.Id == SecurityLog.McpRateLimitedEventId);
        Assert.AreEqual("An MCP request was rejected by the rate limit per API key", record.Message);
    }

    [TestMethod]
    public async Task EachKeyHasItsOwnLimit()
    {
        _blocks.IsEnabled = false;
        for (var i = 0; i < RegistryMcpServer.RequestsPerMinutePerKey + 1; i++) await SendInitializeAsync(ValidKey);

        var response = await SendInitializeAsync("other-key");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode, "Not limited: another key, which isn't valid.");
    }

    [TestMethod]
    public async Task RequestsWithoutKeyHaveALowerLimit()
    {
        _blocks.IsEnabled = false; // Only the rate limit; blocking would answer 403 after two calls.
        for (var i = 0; i < RegistryMcpServer.RequestsPerMinuteWithoutKey; i++)
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await SendInitializeAsync(null)).StatusCode);

        var response = await SendInitializeAsync(null);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await SendInitializeAsync(ValidKey)).StatusCode, "A key has its own limit.");
    }

    [TestMethod]
    public void PublicRootPagesExistInTheApp()
    {
        // The app's content is copied to the output; a public page that is renamed or removed must also be changed in the list.
        var markdown = Path.Combine(AppContext.BaseDirectory, "Content", "Markdown");
        foreach (var page in ContentSearchService.PublicRootPages)
            Assert.IsTrue(File.Exists(Path.Combine(markdown, page + ".md")), $"{page}.md is missing.");
        foreach (var folder in ContentSearchService.PublicFolders)
            Assert.IsTrue(Directory.Exists(Path.Combine(markdown, folder)), $"The folder {folder} is missing.");
    }

    [TestMethod]
    public async Task AddingACargoTypeIsForTheUserOfTheApiKey()
    {
        // Without the user the service answers NotSignedIn at once; with it, it goes on to the database, which here only says it was reached.
        await using var client = await CreateClientAsync();

        var result = await client.CallToolAsync("add_cargo_type", new Dictionary<string, object?>
        {
            ["nhmCode"] = "9503", ["en"] = "Toys", ["de"] = "Spielzeug", ["da"] = "Legetøj", ["sv"] = "Leksaker", ["nb"] = "Leker",
            ["nl"] = "Speelgoed", ["pl"] = "Zabawki", ["fr"] = "Jouets", ["it"] = "Giocattoli",
        });

        Assert.IsTrue(result.IsError, "The fake database was reached.");
        Assert.DoesNotContain("signed-in", Text(result));
    }

    private async Task<McpClient> CreateClientAsync()
    {
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(_client.BaseAddress!, RegistryMcpServer.Path),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { [ApiKeyFilter.HeaderName] = ValidKey },
        }, _client, loggerFactory: null, ownsHttpClient: false);
        return await McpClient.CreateAsync(transport);
    }

    private async Task<HttpResponseMessage> SendInitializeAsync(string? apiKey)
    {
        using var request = InitializeMessage(RegistryMcpServer.Path);
        if (apiKey is not null) request.Headers.Add(ApiKeyFilter.HeaderName, apiKey);
        return await _client.SendAsync(request);
    }

    private static HttpRequestMessage InitializeMessage(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(InitializeRequest, Encoding.UTF8, "application/json") };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return request;
    }

    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    private sealed class FakeApiKeyValidator : IApiKeyValidator
    {
        public Task<ClaimsPrincipal?> FindPrincipalAsync(string? apiKey) => Task.FromResult(apiKey == ValidKey
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()), new Claim(AppClaimTypes.UserId, KeyUserId.ToString())], "ApiKey"))
            : null);
    }

    private sealed class DatabaseReachedFactory : IDbContextFactory<ModulesDbContext>
    {
        public ModulesDbContext CreateDbContext() => throw new InvalidOperationException("The database was reached.");
    }

    private sealed class NoHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => throw new NotSupportedException();
    }
}