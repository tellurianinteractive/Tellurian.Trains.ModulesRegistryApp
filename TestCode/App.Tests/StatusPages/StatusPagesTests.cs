using System.ComponentModel;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Diagnostics;
using ModulesRegistry.Services.Implementations;
using ModulesRegistry.StatusPages;

namespace ModulesRegistry.AppTests.StatusPages;

/// <summary>
/// The error page, the page when the database didn't answer, and the page the service worker shows when the server can't be
/// reached (wwwroot/offline.html), must work when nothing else does: self-contained, in all fully supported languages.
/// </summary>
[TestClass]
public sealed partial class StatusPagesTests
{
    /// <summary>In wwwroot; linked into the test output's StatusPages folder.</summary>
    private const string OfflinePage = "offline.html";

    private static string PagePath(string fileName) => Path.Combine(AppContext.BaseDirectory, "StatusPages", fileName);

    [TestMethod]
    public async Task FailingRequestGetsTheErrorPage()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        await using var app = builder.Build();
        app.UseErrorPage();
        app.MapGet("/fail", (HttpContext _) => { throw new InvalidOperationException("Test failure"); });
        await app.StartAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/fail");

        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.IsTrue(response.Headers.CacheControl?.NoStore);
        var html = await response.Content.ReadAsStringAsync();
        StringAssert.Contains(html, "data-page=\"error\"");
        Assert.DoesNotContain(ErrorPage.RequestIdPlaceholder, html, "The reference must be filled in.");
        Assert.DoesNotContain("Test failure", html, "Exception details must not be shown.");
    }

    [TestMethod]
    public async Task ARequestTheDatabaseDidntAnswerGetsTheUnavailablePage()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/unanswered");

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual(TimeSpan.FromSeconds(ErrorPage.RetryAfterSeconds), response.Headers.RetryAfter?.Delta);
        var html = await response.Content.ReadAsStringAsync();
        StringAssert.Contains(html, "data-page=\"unavailable\"");
        Assert.DoesNotContain(ErrorPage.RequestIdPlaceholder, html, "The reference must be filled in.");
    }

    [TestMethod]
    public async Task AnApiRequestTheDatabaseDidntAnswerGetsProblemDetails()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/api/unanswered");

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.IsNotNull(response.Headers.RetryAfter);
        StringAssert.Contains(await response.Content.ReadAsStringAsync(), $"\"key\":\"{ErrorPage.UnavailableKey}\"");
    }

    /// <summary>An app whose two endpoints fail as when the database doesn't answer, behind the exception handler.</summary>
    private static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddExceptionHandler<UnhandledRequestExceptionHandler>();
        builder.Services.AddProblemDetails();
        var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/unanswered", (HttpContext _) => { throw new InvalidOperationException("Opening failed", new Win32Exception(258)); });
        app.MapGet("/api/unanswered", (HttpContext _) => { throw new InvalidOperationException("Opening failed", new Win32Exception(258)); });
        await app.StartAsync();
        return app;
    }

    [TestMethod]
    [DataRow(ErrorPage.FileName)]
    [DataRow(ErrorPage.UnavailableFileName)]
    [DataRow(OfflinePage)]
    public void PageHasAllFullySupportedLanguages(string fileName)
    {
        var html = File.ReadAllText(PagePath(fileName));

        var sections = SectionLanguage().Matches(html).Select(m => m.Groups[1].Value).ToArray();
        CollectionAssert.AreEquivalent(LanguageExtensions.FullySupportedLanguages, sections);
        var scriptLanguages = ScriptLanguages().Match(html).Groups[1].Value.Split(',').Select(l => l.Trim().Trim('"')).ToArray();
        CollectionAssert.AreEquivalent(LanguageExtensions.FullySupportedLanguages, scriptLanguages);
    }

    [TestMethod]
    [DataRow(ErrorPage.FileName)]
    [DataRow(ErrorPage.UnavailableFileName)]
    [DataRow(OfflinePage)]
    public void PageLoadsNothingElse(string fileName)
    {
        var html = File.ReadAllText(PagePath(fileName));

        Assert.DoesNotContain("<link", html);
        Assert.DoesNotContain(" src=", html);
        Assert.DoesNotContain("@import", html);
        Assert.DoesNotContain("url(", html);
    }

    [GeneratedRegex("<section data-lang=\"([a-z]{2})\"")]
    private static partial Regex SectionLanguage();

    [GeneratedRegex(@"var supported = \[([^\]]*)\]")]
    private static partial Regex ScriptLanguages();
}