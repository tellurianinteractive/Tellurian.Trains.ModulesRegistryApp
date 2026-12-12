using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ModulesRegistry.AppTests.Api;

/// <summary>
/// Starts the real app and generates the public API's OpenAPI document. It was broken (HTTP 500) when an endpoint
/// declared an EF entity as its response type, and endpoints without an HTTP method attribute were left out.
/// </summary>
[TestClass]
public sealed class OpenApiDocumentTests
{
    private static WebApplicationFactory<Program> _factory = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) =>
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestMethod]
    public async Task DocumentDescribesAllPublicEndpoints()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("openapi/v1/openapi.json");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        CollectionAssert.AreEquivalent(
            new[]
            {
                "/api/catalogue", "/api/cargoes", "/api/endprofiles/{id}/drawing", "/api/languages/all/supported", "/api/layouts", "/api/layouts/{id}/modules", "/api/localities/{id}/drawing", "/api/meetings/{countryId}",
                "/api/modules", "/api/modules/owners", "/api/modules/{id}/autodraw", "/api/modules/{id}/skp", "/api/modules/{id}/drawing",
            },
            paths);
        Assert.IsFalse(paths.Any(p => p.StartsWith("/app")), "The app's own /app endpoints must not be in the public API description.");
    }

    [TestMethod]
    [DataRow("/api/cargoes", "CargoType")]
    [DataRow("/api/meetings/{countryId}", "Meeting")]
    public async Task EndpointDocumentsItsResponseType(string path, string schemaName)
    {
        using var client = _factory.CreateClient();

        var json = await client.GetStringAsync("openapi/v1/openapi.json");
        using var document = JsonDocument.Parse(json);

        var responses = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty("get").GetProperty("responses");
        var schema = responses.GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetRawText();
        StringAssert.Contains(schema, $"#/components/schemas/{schemaName}");
        Assert.IsFalse(responses.TryGetProperty("404", out _), "An empty result is 200 with an empty list, not 404.");
    }

    /// <summary>The catalogue is Module Draw's format: documented as JSON with a link to Module Draw's schema, not with a copy of it.</summary>
    [TestMethod]
    public async Task CatalogueIsDocumentedWithModuleDrawsSchema()
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("openapi/v1/openapi.json"));

        var get = document.RootElement.GetProperty("paths").GetProperty("/api/catalogue").GetProperty("get");
        Assert.IsTrue(get.GetProperty("responses").GetProperty("200").GetProperty("content").TryGetProperty("application/json", out _));
        StringAssert.Contains(get.GetProperty("description").GetString(), "schemas/catalogue.v2.json");
        var parameters = get.GetProperty("parameters").EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToList();
        CollectionAssert.AreEquivalent(new[] { "scale", "country" }, parameters);
    }

    [TestMethod]
    public async Task DocumentTellsThatTheApiKeyIsNeededAndTheLicence()
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("openapi/v1/openapi.json"));

        var scheme = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("ApiKey");
        Assert.AreEqual(("apiKey", "header", "X-API-Key"), (scheme.GetProperty("type").GetString(), scheme.GetProperty("in").GetString(), scheme.GetProperty("name").GetString()));
        Assert.IsTrue(document.RootElement.GetProperty("security")[0].TryGetProperty("ApiKey", out _), "It is needed for every endpoint.");
        Assert.AreEqual("MIT License", document.RootElement.GetProperty("info").GetProperty("license").GetProperty("name").GetString());
    }

    [TestMethod]
    public async Task ContactIsAGitHubProfileWithoutAnEmailAddress()
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("openapi/v1/openapi.json"));

        var contact = document.RootElement.GetProperty("info").GetProperty("contact");
        Assert.AreEqual("https://github.com/fjallemark", contact.GetProperty("url").GetString());
        Assert.IsFalse(contact.TryGetProperty("email", out _));
    }

    [TestMethod]
    public async Task AutoDrawIsDocumentedWithModuleDrawsSchema()
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("openapi/v1/openapi.json"));

        var description = document.RootElement.GetProperty("paths").GetProperty("/api/modules/{id}/autodraw").GetProperty("get").GetProperty("description").GetString();
        StringAssert.Contains(description, "schemas/module.v3.json");
    }

    [TestMethod]
    public async Task MeetingSchemaIsTheApiContractNotTheEntity()
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("openapi/v1/openapi.json"));

        var meeting = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("Meeting").GetProperty("properties");
        var properties = meeting.EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("layouts", properties);
        Assert.DoesNotContain("participants", properties);
        Assert.DoesNotContain("organiserGroup", properties);
    }
}