using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Endpoints;
using ModulesRegistry.Security;

namespace ModulesRegistry.AppTests.Endpoints;

/// <summary>
/// Runs the real <c>/app</c> endpoints and authorization policies in a test server, with a test sign-in and fake person data.
/// </summary>
[TestClass]
public sealed class AppEndpointsTests
{
    private const string UserHeader = TestAuthenticationHandler.UserHeader;
    private const int UsersCountryId = TestAuthenticationHandler.UsersCountryId;

    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private FakePersonSearchSource _source = null!;
    private FakeCatalogueSource _catalogue = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _source = new FakePersonSearchSource();
        _catalogue = new FakeCatalogueSource();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, null);
        builder.Services.AddAuthorizationPolicies();
        builder.Services.AddSingleton<IPersonSearchSource>(_source);
        builder.Services.AddSingleton<ICatalogueSource>(_catalogue);
        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapAppEndpoints();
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
    public async Task NotSignedInIsUnauthorized()
    {
        var response = await GetAsync($"{PersonSearchEndpoint.Url}?q=and", user: null);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    [DataRow("no-terms")]
    [DataRow("locked-out")]
    public async Task UserNotMeetingUserPolicyIsForbidden(string user)
    {
        var response = await GetAsync($"{PersonSearchEndpoint.Url}?q=and", user);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("an")]
    [DataRow("  an  ")]
    public async Task QueryShorterThanMinimumIsBadRequest(string query)
    {
        var response = await GetAsync($"{PersonSearchEndpoint.Url}?q={Uri.EscapeDataString(query)}", "user");

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsFalse(_source.WasCalled);
    }

    [TestMethod]
    public async Task ReturnsPersonsFromTheSource()
    {
        _source.Persons = [new(1, "Karl Eliasson, Göteborg, Sweden"), new(2, "Karla Elin, Lund, Sweden")];

        var response = await GetAsync($"{PersonSearchEndpoint.Url}?q={Uri.EscapeDataString("kar eli")}", "user");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var persons = await response.Content.ReadFromJsonAsync<PersonSearchResult[]>();
        Assert.IsNotNull(persons);
        CollectionAssert.AreEqual(new[] { new PersonSearchResult(1, "Karl Eliasson, Göteborg, Sweden"), new PersonSearchResult(2, "Karla Elin, Lund, Sweden") }, persons);
        Assert.AreEqual("kar eli", _source.Text);
    }

    [TestMethod]
    public async Task AsksForAndReturnsAtMostMaximumResults()
    {
        _source.Persons = [.. Enumerable.Range(1, 25).Select(i => new ListboxItem(i, $"Andersson {i}"))];

        var response = await GetAsync($"{PersonSearchEndpoint.Url}?q=and", "user");

        var persons = await response.Content.ReadFromJsonAsync<PersonSearchResult[]>();
        Assert.IsNotNull(persons);
        Assert.HasCount(PersonSearchEndpoint.MaximumResults, persons);
        Assert.AreEqual(PersonSearchEndpoint.MaximumResults, _source.MaxResults);
    }

    [TestMethod]
    public async Task SearchTextIsTrimmed()
    {
        await GetAsync($"{PersonSearchEndpoint.Url}?q={Uri.EscapeDataString("  kar eli  ")}", "user");

        Assert.AreEqual("kar eli", _source.Text);
    }

    [TestMethod]
    public async Task SearchesInUsersCountryByDefault()
    {
        await GetAsync($"{PersonSearchEndpoint.Url}?q=and", "user");

        Assert.AreEqual((UsersCountryId, 0), (_source.CountryId, _source.ExcludeGroupId));
    }

    [TestMethod]
    public async Task PassesCountryAndExcludedGroupToTheSource()
    {
        await GetAsync($"{PersonSearchEndpoint.Url}?q=and&countryId=5&excludeGroupId=7", "user");

        Assert.AreEqual((5, 7), (_source.CountryId, _source.ExcludeGroupId));
    }

    [TestMethod]
    public async Task WithoutAMeetingTheSearchIsLimitedToAuthorisedCountries()
    {
        await GetAsync($"{PersonSearchEndpoint.Url}?q=and&countryId=5", "user");

        Assert.IsFalse(_source.AnyCountry);
        Assert.AreEqual(0, _source.AskedMeetingId, "No meeting, so no organiser lookup.");
    }

    [TestMethod]
    public async Task AnOrganiserOfTheMeetingMaySearchAnyCountry()
    {
        _source.OrganisedMeetingId = 9;

        await GetAsync($"{PersonSearchEndpoint.Url}?q=and&countryId=5&meetingId=9", "user");

        Assert.IsTrue(_source.AnyCountry);
        Assert.AreEqual(5, _source.CountryId);
    }

    [TestMethod]
    public async Task OthersMayNotSearchAnyCountryForAMeeting()
    {
        _source.OrganisedMeetingId = 9;

        await GetAsync($"{PersonSearchEndpoint.Url}?q=and&countryId=5&meetingId=8", "user");

        Assert.AreEqual(8, _source.AskedMeetingId);
        Assert.IsFalse(_source.AnyCountry);
    }

    [TestMethod]
    [DataRow(null, HttpStatusCode.Unauthorized)]
    [DataRow("user", HttpStatusCode.Forbidden)]
    [DataRow("country-admin", HttpStatusCode.Forbidden)]
    public async Task OnlyGlobalAdministratorsDownloadTheCatalogue(string? user, HttpStatusCode expected)
    {
        var response = await GetAsync(CatalogueDownloadEndpoint.Url, user);

        Assert.AreEqual(expected, response.StatusCode);
        Assert.IsFalse(_catalogue.WasCalled);
    }

    [TestMethod]
    public async Task AGlobalAdministratorDownloadsTheCatalogueAsAFile()
    {
        var response = await GetAsync($"{CatalogueDownloadEndpoint.Url}?scale=H0&country=se", "global-admin");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(("H0", "se"), (_catalogue.Scale, _catalogue.Country));
        Assert.AreEqual(FakeCatalogueSource.Content, await response.Content.ReadAsStringAsync());
        Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.AreEqual("ModulesRegistry-H0-SE.catalogue.json", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName);
    }

    [TestMethod]
    [DataRow(null, null, "ModulesRegistry.catalogue.json")]
    [DataRow("", " ", "ModulesRegistry.catalogue.json")]
    [DataRow("H0", null, "ModulesRegistry-H0.catalogue.json")]
    [DataRow(null, "dk", "ModulesRegistry-DK.catalogue.json")]
    [DataRow("../H0", "s/e", "ModulesRegistry-H0-SE.catalogue.json")]
    public void TheFileNameTellsWhatTheCatalogueIsLimitedTo(string? scale, string? country, string expected)
    {
        Assert.AreEqual(expected, CatalogueDownloadEndpoint.FileName(scale, country));
    }

    [TestMethod]
    public void AllAppEndpointsAreReadOnly()
    {
        var appEndpoints = _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith(AppEndpoints.Prefix, StringComparison.OrdinalIgnoreCase) == true)
            .ToList();

        Assert.IsNotEmpty(appEndpoints);
        foreach (var endpoint in appEndpoints)
        {
            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [];
            CollectionAssert.AreEqual(new[] { HttpMethods.Get }, methods.ToArray(), endpoint.RoutePattern.RawText);
        }
    }

    private Task<HttpResponseMessage> GetAsync(string url, string? user)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (user is not null) request.Headers.Add(UserHeader, user);
        return _client.SendAsync(request);
    }

    private sealed class FakePersonSearchSource : IPersonSearchSource
    {
        public IReadOnlyList<ListboxItem> Persons { get; set; } = [];
        public bool WasCalled { get; private set; }
        public int CountryId { get; private set; }
        public int ExcludeGroupId { get; private set; }
        public string? Text { get; private set; }
        public int MaxResults { get; private set; }
        public bool AnyCountry { get; private set; }
        public int OrganisedMeetingId { get; set; }
        public int AskedMeetingId { get; private set; }

        public Task<IReadOnlyList<ListboxItem>> SearchAsync(ClaimsPrincipal principal, int countryId, string text, int excludeGroupId, int maxResults, bool anyCountry, CancellationToken cancellationToken = default)
        {
            (WasCalled, CountryId, ExcludeGroupId, Text, MaxResults, AnyCountry) = (true, countryId, excludeGroupId, text, maxResults, anyCountry);
            return Task.FromResult(Persons);
        }

        public Task<bool> IsMeetingOrganiserAsync(ClaimsPrincipal principal, int meetingId)
        {
            AskedMeetingId = meetingId;
            return Task.FromResult(meetingId == OrganisedMeetingId);
        }
    }

    private sealed class FakeCatalogueSource : ICatalogueSource
    {
        public const string Content = """{ "format": "tellurian-drawing" }""";
        public bool WasCalled { get; private set; }
        public string? Scale { get; private set; }
        public string? Country { get; private set; }

        public Task<string> CatalogueFileAsync(string? scale, string? country)
        {
            (WasCalled, Scale, Country) = (true, scale, country);
            return Task.FromResult(Content);
        }
    }
}