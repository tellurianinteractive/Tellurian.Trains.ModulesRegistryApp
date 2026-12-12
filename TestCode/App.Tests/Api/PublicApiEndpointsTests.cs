using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Api;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.AppTests.Api;

/// <summary>
/// Runs the real <c>/api</c> endpoints and API key filter in a test server, with fake data and API keys.
/// The JSON must be exactly what the earlier MVC controllers returned, since external systems consume it.
/// </summary>
[TestClass]
public sealed class PublicApiEndpointsTests
{
    private const string ValidKey = "valid-key";
    private const string ModuleDrawOrigin = "https://draw.example.net";
    private const int KeyUserId = 42;

    /// <summary>
    /// The JSON options the MVC controllers were configured with (in Program.cs, before step 2.1B), on top of the MVC defaults.
    /// The encoder isn't in Program.cs: MVC's output formatter used the relaxed one when none was configured (found by comparing with production).
    /// Written out here on purpose, so a change in <see cref="PublicApiJson"/> is caught.
    /// </summary>
    private static readonly JsonSerializerOptions FormerControllerOptions = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        WriteIndented = true,
        ReferenceHandler = ReferenceHandler.Preserve,
        MaxDepth = 200,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private FakePublicApiSource _source = null!;
    private FakeApiCallerBlocks _blocks = null!;
    private FakeLogCollector _logs = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _source = new FakePublicApiSource();
        _blocks = new FakeApiCallerBlocks();
        _logs = new FakeLogCollector();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().AddProvider(new FakeLoggerProvider(_logs));
        builder.Services.AddPublicApi(ModuleDrawOrigin);
        builder.Services.AddSingleton<IPublicApiSource>(_source);
        builder.Services.AddSingleton<IApiKeyValidator>(new FakeApiKeyValidator());
        builder.Services.AddSingleton<IApiCallerBlocks>(_blocks);
        _app = builder.Build();
        _app.UseCors();
        _app.MapPublicApi();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [TestMethod]
    [DataRow("/api/cargoes")]
    [DataRow("/api/catalogue")]
    [DataRow("/api/languages/all/supported")]
    [DataRow("/api/meetings")]
    [DataRow("/api/meetings/1")]
    [DataRow("/api/unknown/path")]
    public async Task WithoutApiKeyIsUnauthorizedWithEmptyBody(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task WithInvalidApiKeyIsUnauthorized()
    {
        var response = await GetAsync("/api/cargoes", "wrong-key");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task CallWithValidKeyIsLoggedWithTheUserId()
    {
        await GetAsync("/api/cargoes");
        await GetAsync("/api/cargoes", "wrong-key");

        var record = _logs.GetSnapshot().Single(r => r.Id.Id == SecurityLog.ApiKeyAuthenticatedEventId);
        Assert.AreEqual($"User {KeyUserId} called the API with an API key", record.Message);
        var counted = _app.Services.GetRequiredService<UserActivityRecorder>().TakeRecorded().Single();
        Assert.AreEqual((KeyUserId, ModulesRegistry.Data.UserActivityKind.Api, 1), (counted.UserId, counted.Kind, counted.Count));
    }

    [TestMethod]
    public async Task AddressIsBlockedAfterTwoInvalidKeys()
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await GetAsync("/api/cargoes", "wrong-key")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await GetAsync("/api/cargoes", "another-wrong-key")).StatusCode);

        var response = await GetAsync("/api/cargoes", "a-third-wrong-key");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Blocked until 2026-12-09 12:00 UTC", await response.Content.ReadAsStringAsync());
        Assert.IsFalse(_source.WasCalled);
        Assert.AreEqual(1, _logs.GetSnapshot().Count(r => r.Id.Id == SecurityLog.ApiCallerBlockedEventId), "Logged once, when the address became blocked.");
    }

    [TestMethod]
    public async Task AddressIsBlockedAfterTwoCallsWithoutKey()
    {
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/cargoes")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/meetings")).StatusCode);

        Assert.AreEqual(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/cargoes")).StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task AValidKeyWorksFromABlockedAddressAndLiftsTheBlock()
    {
        for (var i = 0; i < 2; i++) await _client.GetAsync("/api/cargoes");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await _client.GetAsync("/api/cargoes")).StatusCode);

        Assert.AreEqual(HttpStatusCode.OK, (await GetAsync("/api/cargoes")).StatusCode);

        Assert.AreEqual(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/cargoes")).StatusCode, "Not blocked, and counted from the start.");
        Assert.AreEqual(1, _logs.GetSnapshot().Count(r => r.Id.Id == SecurityLog.ApiCallerBlockLiftedEventId));
    }

    [TestMethod]
    public async Task AHeadRequestWithoutKeyIsNotCounted()
    {
        for (var i = 0; i < 3; i++)
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await _client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/api/catalogue"))).StatusCode);

        Assert.AreEqual(0, _blocks.InvalidKeys);
    }

    [TestMethod]
    public async Task CallsWithValidKeyAreNotCounted()
    {
        for (var i = 0; i < 3; i++) await GetAsync("/api/cargoes");

        Assert.AreEqual(0, _blocks.InvalidKeys);
    }

    [TestMethod]
    public async Task ApiKeyInQueryStringIsAccepted()
    {
        var response = await _client.GetAsync($"/api/cargoes?apiKey={ValidKey}");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow("/api/unknown/path")]
    [DataRow("/api/layouts/7/vehicles")] // Removed in step 2.1C: it was never backed by data.
    public async Task UnknownPathWithApiKeyIsNotFound(string url)
    {
        var response = await GetAsync(url);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task SupportedLanguagesHaveTheFormerFormat()
    {
        var response = await GetAsync("/api/languages/all/supported");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        // The service returns a string[]. ReferenceHandler.Preserve doesn't add $id/$values to arrays, only to lists.
        var expected = """
            [
              "en",
              "de",
              "sv"
            ]
            """;
        Assert.AreEqual(expected.ReplaceLineEndings("\n"), (await response.Content.ReadAsStringAsync()).ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public async Task CargoTypesHaveTheFormerFormat()
    {
        var json = await GetJsonAsync("/api/cargoes");

        Assert.AreEqual(FormerControllerJson(_source.CargoTypes), json);
        StringAssert.Contains(json, "\"nhmCode\": 12345");
        StringAssert.Contains(json, "\"$values\"");
    }

    [TestMethod]
    public async Task MeetingsHaveTheFormerFormat()
    {
        var json = await GetJsonAsync("/api/meetings");

        Assert.AreEqual(FormerControllerJson(_source.Meetings), json);
        StringAssert.Contains(json, "\"layouts\"");
        StringAssert.Contains(json, "\"location\": \"Borås\"", "Non-ASCII letters must not be escaped, as in the former format.");
    }

    [TestMethod]
    [DataRow("/api/meetings", null, null)]
    [DataRow("/api/meetings/0", null, null)]
    [DataRow("/api/meetings/3", 3, null)]
    [DataRow("/api/meetings?countries=se,dk", null, "se,dk")]
    [DataRow("/api/meetings/3?countries=se", 3, "se")]
    public async Task MeetingsPassCountryFilters(string url, int? countryId, string? countries)
    {
        await GetAsync(url);

        Assert.AreEqual((countryId, countries), _source.LastMeetingsQuery);
    }

    [TestMethod]
    [DataRow("/api/cargoes")]
    [DataRow("/api/meetings")]
    public async Task EmptyResultIsAnEmptyList(string url)
    {
        _source.ReturnEmpty = true;

        var json = await GetJsonAsync(url);

        var expected = """
            {
              "$id": "1",
              "$values": []
            }
            """;
        Assert.AreEqual(expected.ReplaceLineEndings("\n"), json.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public async Task TheCatalogueIsModuleDrawsFile()
    {
        var response = await GetAsync("/api/catalogue");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.AreEqual(FakePublicApiSource.CatalogueFile, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("/api/catalogue", null, null)]
    [DataRow("/api/catalogue?scale=H0", "H0", null)]
    [DataRow("/api/catalogue?scale=N&country=se", "N", "se")]
    public async Task TheCataloguePassesItsFilters(string url, string? scale, string? country)
    {
        await GetAsync(url);

        Assert.AreEqual((scale, country), _source.LastCatalogueQuery);
    }

    [TestMethod]
    public async Task ModuleDrawMayFetchTheCatalogue()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/catalogue");
        request.Headers.Add(ApiKeyFilter.HeaderName, ValidKey);
        request.Headers.Add("Origin", ModuleDrawOrigin);

        var response = await _client.SendAsync(request);

        Assert.AreEqual(ModuleDrawOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [TestMethod]
    public async Task ModuleDrawMaySendTheApiKeyForTheCatalogue()
    {
        var response = await PreflightAsync(ModuleDrawOrigin, "GET", "/api/catalogue", ApiKeyFilter.HeaderName);

        Assert.AreEqual(ModuleDrawOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        StringAssert.Contains(string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")), ApiKeyFilter.HeaderName, StringComparison.OrdinalIgnoreCase);
        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Credentials"), "No cookies: the user is the API key's.");
    }

    [TestMethod]
    public async Task OtherOriginsMayNotFetchTheCatalogue()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/catalogue");
        request.Headers.Add(ApiKeyFilter.HeaderName, ValidKey);
        request.Headers.Add("Origin", "https://other.example.net");

        var response = await _client.SendAsync(request);

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task OtherEndpointsAreNotOpenToModuleDraw()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/cargoes");
        request.Headers.Add(ApiKeyFilter.HeaderName, ValidKey);
        request.Headers.Add("Origin", ModuleDrawOrigin);

        var response = await _client.SendAsync(request);

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private const string DrawingUrl = "/api/endprofiles/7/drawing";
    private static readonly byte[] DrawingFile = Encoding.UTF8.GetBytes("""{ "format": "tellurian-drawing", "kind": "EndProfile" }""");

    private Task<HttpResponseMessage> PostDrawingAsync(byte[] content, string? apiKey = ValidKey, string url = DrawingUrl)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new ByteArrayContent(content) };
        request.Content.Headers.ContentType = new("application/json");
        if (apiKey is not null) request.Headers.Add(ApiKeyFilter.HeaderName, apiKey);
        return _client.SendAsync(request);
    }

    [TestMethod]
    public async Task SavingADrawingNeedsAnApiKey()
    {
        var response = await PostDrawingAsync(DrawingFile, apiKey: null);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task ADrawingIsSavedForTheKeysUserWithTheMeasures()
    {
        var response = await PostDrawingAsync(DrawingFile);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var (userId, endProfileId, content) = _source.LastDrawingUpload!.Value;
        Assert.AreEqual(KeyUserId, userId, "The user of the request is the API key's.");
        Assert.AreEqual(7, endProfileId);
        CollectionAssert.AreEqual(DrawingFile, content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(7, json.RootElement.GetProperty("endProfileId").GetInt32());
        Assert.AreEqual(500, json.RootElement.GetProperty("widthMillimeter").GetInt32());
        Assert.AreEqual(200, json.RootElement.GetProperty("heightMillimeter").GetInt32());
    }

    [TestMethod]
    [DataRow(EndProfileDrawingUploadStatus.NotFound, null, HttpStatusCode.NotFound, "NotFound")]
    [DataRow(EndProfileDrawingUploadStatus.NotAuthorised, null, HttpStatusCode.Forbidden, "NotAuthorized")]
    [DataRow(EndProfileDrawingUploadStatus.Invalid, "NotAnEndProfileDrawing", HttpStatusCode.BadRequest, "NotAnEndProfileDrawing")]
    [DataRow(EndProfileDrawingUploadStatus.Conflict, "EndProfileDrawingIsOlder", HttpStatusCode.Conflict, "EndProfileDrawingIsOlder")]
    [DataRow(EndProfileDrawingUploadStatus.TooLarge, "UploadFileToLarge", HttpStatusCode.RequestEntityTooLarge, "UploadFileToLarge")]
    public async Task ADrawingThatIsNotSavedIsAProblemWithItsReason(EndProfileDrawingUploadStatus status, string? messageKey, HttpStatusCode expected, string expectedKey)
    {
        _source.DrawingUploadResult = new(status, messageKey);

        var response = await PostDrawingAsync(DrawingFile);

        Assert.AreEqual(expected, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(expectedKey, json.RootElement.GetProperty("key").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
    }

    [TestMethod]
    public async Task ADrawingLargerThanTheLimitIsNotRead()
    {
        var response = await PostDrawingAsync(new byte[DocumentService.MaxEndProfileDrawingSize + 1]);

        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.IsNull(_source.LastDrawingUpload);
    }

    [TestMethod]
    public async Task ADrawingIsSavedOnlyWithPost()
    {
        var response = await GetAsync(DrawingUrl);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.IsNull(_source.LastDrawingUpload);
    }

    [TestMethod]
    public async Task ModuleDrawMaySendADrawing()
    {
        var response = await PreflightAsync(ModuleDrawOrigin);

        Assert.AreEqual(ModuleDrawOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        StringAssert.Contains(string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")), ApiKeyFilter.HeaderName, StringComparison.OrdinalIgnoreCase);
        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Credentials"), "No cookies: the user is the API key's.");
    }

    [TestMethod]
    public async Task OtherOriginsMayNotSendADrawing()
    {
        var response = await PreflightAsync("https://other.example.net");

        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private const string LocalityDrawingUrl = "/api/localities/9/drawing";
    private static readonly byte[] LocalityDrawingFile = Encoding.UTF8.GetBytes("""{ "format": "tellurian-drawing", "kind": "Hall" }""");

    [TestMethod]
    public async Task SavingALocalityDrawingNeedsAnApiKey()
    {
        var response = await PostDrawingAsync(LocalityDrawingFile, apiKey: null, url: LocalityDrawingUrl);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task ALocalityDrawingIsSavedForTheKeysUser()
    {
        var response = await PostDrawingAsync(LocalityDrawingFile, url: LocalityDrawingUrl);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var (userId, localityId, content) = _source.LastLocalityDrawingUpload!.Value;
        Assert.AreEqual(KeyUserId, userId, "The user of the request is the API key's.");
        Assert.AreEqual(9, localityId);
        CollectionAssert.AreEqual(LocalityDrawingFile, content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(9, json.RootElement.GetProperty("localityId").GetInt32());
    }

    [TestMethod]
    [DataRow(LocalityDrawingUploadStatus.NotFound, null, HttpStatusCode.NotFound, "NotFound")]
    [DataRow(LocalityDrawingUploadStatus.NotAuthorised, null, HttpStatusCode.Forbidden, "NotAuthorized")]
    [DataRow(LocalityDrawingUploadStatus.Invalid, "NotALocalityDrawing", HttpStatusCode.BadRequest, "NotALocalityDrawing")]
    [DataRow(LocalityDrawingUploadStatus.Conflict, "LocalityDrawingIsOlder", HttpStatusCode.Conflict, "LocalityDrawingIsOlder")]
    [DataRow(LocalityDrawingUploadStatus.TooLarge, "UploadFileToLarge", HttpStatusCode.RequestEntityTooLarge, "UploadFileToLarge")]
    public async Task ALocalityDrawingThatIsNotSavedIsAProblemWithItsReason(LocalityDrawingUploadStatus status, string? messageKey, HttpStatusCode expected, string expectedKey)
    {
        _source.LocalityDrawingUploadResult = new(status, messageKey);

        var response = await PostDrawingAsync(LocalityDrawingFile, url: LocalityDrawingUrl);

        Assert.AreEqual(expected, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(expectedKey, json.RootElement.GetProperty("key").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
    }

    [TestMethod]
    public async Task ALocalityDrawingLargerThanTheLimitIsNotRead()
    {
        var response = await PostDrawingAsync(new byte[DocumentService.MaxLocalityDrawingSize + 1], url: LocalityDrawingUrl);

        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.IsNull(_source.LastLocalityDrawingUpload);
    }

    [TestMethod]
    public async Task ModuleDrawMaySendALocalityDrawing()
    {
        var response = await PreflightAsync(ModuleDrawOrigin, url: LocalityDrawingUrl);

        Assert.AreEqual(ModuleDrawOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [TestMethod]
    public async Task TheLayoutsAreLimitedToACountryAndAScale()
    {
        var response = await GetAsync("/api/layouts?country=se&scale=H0");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual((KeyUserId, "se", "H0"), _source.LastLayoutsQuery);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var layout = json.RootElement.EnumerateArray().Single();
        Assert.AreEqual((FakePublicApiSource.LayoutId, "2026-11-20", true), (layout.GetProperty("id").GetInt32(), layout.GetProperty("startDate").GetString(), layout.GetProperty("isOpenForRegistration").GetBoolean()));
    }

    [TestMethod]
    public async Task TheModulesOfALayoutHaveTheirFilesAsJson()
    {
        var response = await GetAsync($"/api/layouts/{FakePublicApiSource.LayoutId}/modules");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var module = json.RootElement.GetProperty("modules").EnumerateArray().Single();
        Assert.AreEqual("tellurian-drawing", module.GetProperty("file").GetProperty("format").GetString());
        Assert.AreEqual("Norrland", module.GetProperty("regions")[0].GetProperty("name").GetString());
        Assert.AreEqual(HttpStatusCode.NotFound, (await GetAsync("/api/layouts/99/modules")).StatusCode);
    }

    private const string ModuleDrawingUrl = "/api/modules/5/drawing";
    private static readonly byte[] ModuleDrawingFile = Encoding.UTF8.GetBytes("""{ "format": "tellurian-drawing", "kind": "Module" }""");

    [TestMethod]
    [DataRow("/api/layouts")]
    [DataRow("/api/layouts/8/modules")]
    [DataRow("/api/modules/owners")]
    [DataRow("/api/modules")]
    [DataRow("/api/modules/5/autodraw")]
    [DataRow("/api/modules/5/drawing")]
    [DataRow("/api/modules/5/skp")]
    public async Task ModuleEndpointsNeedAnApiKey(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task ModuleOwnersAreForTheKeysUser()
    {
        var response = await GetAsync("/api/modules/owners?query=Anna&country=se&scale=H0");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual((KeyUserId, "Anna", "se", "H0"), _source.LastOwnersQuery!.Value);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var first = json.RootElement[0];
        Assert.AreEqual("Person", first.GetProperty("kind").GetString());
        Assert.AreEqual(7, first.GetProperty("id").GetInt32());
        Assert.AreEqual("Group", json.RootElement[1].GetProperty("kind").GetString());
    }

    [TestMethod]
    public async Task ModulesOfAGroupAreForTheKeysUser()
    {
        var response = await GetAsync("/api/modules?groupId=3&scale=H0");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual((KeyUserId, (int?)null, (int?)3, "H0"), _source.LastModulesQuery!.Value);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var module = json.RootElement[0];
        Assert.AreEqual(5, module.GetProperty("id").GetInt32());
        Assert.AreEqual("FREMO/H0-RE", module.GetProperty("standard").GetString());
        Assert.IsTrue(module.GetProperty("hasSkpDrawing").GetBoolean());
    }

    [TestMethod]
    public async Task AutoDrawParametersAreModuleDrawsJson()
    {
        var response = await GetAsync("/api/modules/5/autodraw");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.AreEqual(FakePublicApiSource.AutoDrawJson, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task AModulesDrawingIsModuleDrawsJson()
    {
        var response = await GetAsync(ModuleDrawingUrl);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        CollectionAssert.AreEqual(ModuleDrawingFile, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    public async Task ASkpDrawingIsAFile()
    {
        var response = await GetAsync("/api/modules/5/skp");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/octet-stream", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("Tellby.skp", response.Content.Headers.ContentDisposition?.FileName);
        CollectionAssert.AreEqual(FakePublicApiSource.SkpContent, await response.Content.ReadAsByteArrayAsync());
    }

    [TestMethod]
    [DataRow("/api/modules/5/autodraw", ModuleApiStatus.NotFound, HttpStatusCode.NotFound)]
    [DataRow("/api/modules/5/autodraw", ModuleApiStatus.NotAuthorised, HttpStatusCode.Forbidden)]
    [DataRow("/api/modules/5/drawing", ModuleApiStatus.NotFound, HttpStatusCode.NotFound)]
    [DataRow("/api/modules/5/drawing", ModuleApiStatus.NotAuthorised, HttpStatusCode.Forbidden)]
    [DataRow("/api/modules/5/skp", ModuleApiStatus.NotFound, HttpStatusCode.NotFound)]
    [DataRow("/api/modules/5/skp", ModuleApiStatus.NotAuthorised, HttpStatusCode.Forbidden)]
    public async Task AModuleThatIsNotGivenIsAProblem(string url, ModuleApiStatus status, HttpStatusCode expected)
    {
        _source.ModuleStatus = status;

        var response = await GetAsync(url);

        Assert.AreEqual(expected, response.StatusCode);
    }

    [TestMethod]
    public async Task AModuleDrawingIsSavedForTheKeysUser()
    {
        var response = await PostDrawingAsync(ModuleDrawingFile, url: ModuleDrawingUrl);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var (userId, moduleId, content) = _source.LastModuleDrawingUpload!.Value;
        Assert.AreEqual(KeyUserId, userId);
        Assert.AreEqual(5, moduleId);
        CollectionAssert.AreEqual(ModuleDrawingFile, content);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(5, json.RootElement.GetProperty("moduleId").GetInt32());
    }

    [TestMethod]
    [DataRow(ModuleDrawingUploadStatus.NotFound, null, HttpStatusCode.NotFound, "NotFound")]
    [DataRow(ModuleDrawingUploadStatus.NotAuthorised, null, HttpStatusCode.Forbidden, "NotAuthorized")]
    [DataRow(ModuleDrawingUploadStatus.Invalid, "NotAModuleDrawing", HttpStatusCode.BadRequest, "NotAModuleDrawing")]
    [DataRow(ModuleDrawingUploadStatus.Conflict, "ModuleDrawingIsOlder", HttpStatusCode.Conflict, "ModuleDrawingIsOlder")]
    [DataRow(ModuleDrawingUploadStatus.TooLarge, "UploadFileToLarge", HttpStatusCode.RequestEntityTooLarge, "UploadFileToLarge")]
    public async Task AModuleDrawingThatIsNotSavedIsAProblemWithItsReason(ModuleDrawingUploadStatus status, string? messageKey, HttpStatusCode expected, string expectedKey)
    {
        _source.ModuleDrawingUploadResult = new(status, messageKey);

        var response = await PostDrawingAsync(ModuleDrawingFile, url: ModuleDrawingUrl);

        Assert.AreEqual(expected, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(expectedKey, json.RootElement.GetProperty("key").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
    }

    [TestMethod]
    public async Task AModuleDrawingLargerThanTheLimitIsNotRead()
    {
        var response = await PostDrawingAsync(new byte[DocumentService.MaxModuleDrawingSize + 1], url: ModuleDrawingUrl);

        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.IsNull(_source.LastModuleDrawingUpload);
    }

    [TestMethod]
    [DataRow("POST", ModuleDrawingUrl)]
    [DataRow("GET", "/api/layouts")]
    [DataRow("GET", "/api/layouts/8/modules")]
    [DataRow("GET", "/api/modules")]
    [DataRow("GET", ModuleDrawingUrl)]
    [DataRow("GET", "/api/modules/owners")]
    [DataRow("GET", "/api/modules/5/autodraw")]
    public async Task ModuleDrawMayCallTheModuleEndpoints(string method, string url)
    {
        var response = await PreflightAsync(ModuleDrawOrigin, method, url, method == "GET" ? ApiKeyFilter.HeaderName : $"{ApiKeyFilter.HeaderName},content-type");

        Assert.AreEqual(ModuleDrawOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    private Task<HttpResponseMessage> PreflightAsync(string origin, string method = "POST", string url = DrawingUrl, string headers = $"{ApiKeyFilter.HeaderName},content-type")
    {
        var request = new HttpRequestMessage(HttpMethod.Options, url);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", headers);
        return _client.SendAsync(request);
    }

    private static string FormerControllerJson<T>(T value) where T : notnull =>
        JsonSerializer.Serialize(value, value.GetType(), FormerControllerOptions);

    private async Task<string> GetJsonAsync(string url)
    {
        var response = await GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        return await response.Content.ReadAsStringAsync();
    }

    private Task<HttpResponseMessage> GetAsync(string url, string apiKey = ValidKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(ApiKeyFilter.HeaderName, apiKey);
        return _client.SendAsync(request);
    }

    private sealed class FakeApiKeyValidator : IApiKeyValidator
    {
        public Task<ClaimsPrincipal?> FindPrincipalAsync(string? apiKey) => Task.FromResult(apiKey == ValidKey
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(AppClaimTypes.UserId, KeyUserId.ToString())], "ApiKey"))
            : null);
    }

    private sealed class FakePublicApiSource : IPublicApiSource
    {
        public bool WasCalled { get; private set; }
        public bool ReturnEmpty { get; set; }
        public (int?, string?)? LastMeetingsQuery { get; private set; }
        public (string?, string?)? LastCatalogueQuery { get; private set; }
        public (int UserId, int EndProfileId, byte[] Content)? LastDrawingUpload { get; private set; }
        public EndProfileDrawingUpload DrawingUploadResult { get; set; } = new(EndProfileDrawingUploadStatus.Saved, null, 500, 200);
        public (int UserId, int LocalityId, byte[] Content)? LastLocalityDrawingUpload { get; private set; }
        public LocalityDrawingUpload LocalityDrawingUploadResult { get; set; } = new(LocalityDrawingUploadStatus.Saved);
        public (int UserId, int ModuleId, byte[] Content)? LastModuleDrawingUpload { get; private set; }
        public ModuleDrawingUpload ModuleDrawingUploadResult { get; set; } = new(ModuleDrawingUploadStatus.Saved);
        public (int UserId, string? Query, string? Country, string? Scale)? LastOwnersQuery { get; private set; }
        public (int UserId, int? PersonId, int? GroupId, string? Scale)? LastModulesQuery { get; private set; }
        public ModuleApiStatus ModuleStatus { get; set; } = ModuleApiStatus.Found;
        public const string AutoDrawJson = """{ "name": "Tellby", "standard": "FREMO/H0-RE" }""";
        public static readonly byte[] SkpContent = [1, 2, 3, 4];
        public const string CatalogueFile = """{ "format": "tellurian-drawing", "kind": "Catalogue", "schemaVersion": 2, "content": {} }""";

        public Task<EndProfileDrawingUpload> SaveEndProfileDrawingAsync(ClaimsPrincipal principal, int endProfileId, byte[] content)
        {
            WasCalled = true;
            LastDrawingUpload = (principal.UserId(), endProfileId, content);
            return Task.FromResult(DrawingUploadResult);
        }

        public Task<LocalityDrawingUpload> SaveLocalityDrawingAsync(ClaimsPrincipal principal, int localityId, byte[] content)
        {
            WasCalled = true;
            LastLocalityDrawingUpload = (principal.UserId(), localityId, content);
            return Task.FromResult(LocalityDrawingUploadResult);
        }

        public Task<ModuleDrawingUpload> SaveModuleDrawingAsync(ClaimsPrincipal principal, int moduleId, byte[] content)
        {
            WasCalled = true;
            LastModuleDrawingUpload = (principal.UserId(), moduleId, content);
            return Task.FromResult(ModuleDrawingUploadResult);
        }

        public Task<IReadOnlyList<ModuleOwnerChoice>> ModuleOwnersAsync(ClaimsPrincipal principal, string? query, string? country, string? scale)
        {
            WasCalled = true;
            LastOwnersQuery = (principal.UserId(), query, country, scale);
            return Task.FromResult<IReadOnlyList<ModuleOwnerChoice>>([new(ModuleOwnerChoice.Person, 7, "Anna Ägare"), new(ModuleOwnerChoice.Group, 3, "Club")]);
        }

        public Task<IReadOnlyList<ModuleForDrawing>> ModulesForDrawingAsync(ClaimsPrincipal principal, int? personId, int? groupId, string? scale)
        {
            WasCalled = true;
            LastModulesQuery = (principal.UserId(), personId, groupId, scale);
            return Task.FromResult<IReadOnlyList<ModuleForDrawing>>(
                [new(5, "Tellby", null, "H0", "FREMO/H0-RE", 1, 1000, 500, 1000, null, null, 2, false, false, false, false, false, false, false, true)]);
        }

        public (int UserId, string? Country, string? Scale)? LastLayoutsQuery { get; private set; }
        public const int LayoutId = 8;
        public static readonly LayoutForDrawing Layout = new(LayoutId, 10, "Autumn meeting", "RE", "Epoch IV", "Borås", "Hall", null, "SE",
            new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 22), "FREMO/H0-RE", Guid.Empty, "H0", 1970, 1980, true, new DateOnly(2026, 11, 1), 1, 0);

        public Task<IReadOnlyList<LayoutForDrawing>> LayoutsForDrawingAsync(ClaimsPrincipal principal, string? country, string? scale)
        {
            WasCalled = true;
            LastLayoutsQuery = (principal.UserId(), country, scale);
            return Task.FromResult<IReadOnlyList<LayoutForDrawing>>([Layout]);
        }

        public Task<LayoutModulesForDrawing?> LayoutModulesForDrawingAsync(ClaimsPrincipal principal, int layoutId)
        {
            WasCalled = true;
            var file = JsonSerializer.Deserialize<JsonElement>("""{ "format": "tellurian-drawing", "kind": "Module" }""");
            return Task.FromResult(layoutId == LayoutId ? new LayoutModulesForDrawing(Layout, [new(5, true, file, null, [new(3, "Norrland", "SE", "#ffff00")])]) : null);
        }

        public Task<(ModuleApiStatus Status, string? Json)> ModuleDrawingAsync(ClaimsPrincipal principal, int moduleId)
        {
            WasCalled = true;
            return Task.FromResult<(ModuleApiStatus, string?)>((ModuleStatus, ModuleStatus == ModuleApiStatus.Found ? Encoding.UTF8.GetString(ModuleDrawingFile) : null));
        }

        public Task<(ModuleApiStatus Status, string? Json)> AutoDrawParametersAsync(ClaimsPrincipal principal, int moduleId)
        {
            WasCalled = true;
            return Task.FromResult<(ModuleApiStatus, string?)>((ModuleStatus, ModuleStatus == ModuleApiStatus.Found ? AutoDrawJson : null));
        }

        public Task<(ModuleApiStatus Status, byte[]? Content, string? FileName)> SkpDrawingAsync(ClaimsPrincipal principal, int moduleId)
        {
            WasCalled = true;
            return Task.FromResult<(ModuleApiStatus, byte[]?, string?)>(ModuleStatus == ModuleApiStatus.Found ? (ModuleStatus, SkpContent, "Tellby.skp") : (ModuleStatus, null, null));
        }

        public List<CargoType> CargoTypes { get; } =
        [
            new(1, 12345, "Gbs") { Translations = [new("en", "Timber"), new("sv", "Timmer")] },
            new(2, 23456, null),
        ];

        public List<Meeting> Meetings { get; } =
        [
            new(10, "Autumn meeting", "Borås", "Sweden", "FREMO Sweden", new DateTime(2026, 11, 20), new DateTime(2026, 11, 22), "H0", "Confirmed")
            {
                Layouts = [new(100, "Swedish branch line", "H0-RE", 87, "Notes") { FirstYear = 1950, LastYear = 1970 }],
            },
        ];

        public Task<IEnumerable<CargoType>> CargoTypesAsync()
        {
            WasCalled = true;
            // The services return a List<T>, also when it's empty, and the JSON format depends on the runtime type.
            // So the target of [] is List<T>: aimed at IEnumerable<T> the compiler may create an array instead.
            List<CargoType> result = ReturnEmpty ? [] : CargoTypes;
            return Task.FromResult<IEnumerable<CargoType>>(result);
        }

        public IEnumerable<string> SupportedLanguages()
        {
            WasCalled = true;
            return new[] { "en", "de", "sv" };
        }

        public Task<IEnumerable<Meeting>> MeetingsAsync(int? countryId, string? countries)
        {
            WasCalled = true;
            LastMeetingsQuery = (countryId, countries);
            List<Meeting> result = ReturnEmpty ? [] : Meetings;
            return Task.FromResult<IEnumerable<Meeting>>(result);
        }

        public Task<string> CatalogueAsync(string? scale, string? country)
        {
            WasCalled = true;
            LastCatalogueQuery = (scale, country);
            return Task.FromResult(CatalogueFile);
        }
    }
}