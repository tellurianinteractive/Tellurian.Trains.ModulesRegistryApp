using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Questions as users ask them, searched for in the app's real help texts: the page that answers must be among the first three
/// sections. The App project's content files are copied to this test project's output.
/// </summary>
[TestClass]
public sealed class ContentSearchQuestionsTests
{
    [TestMethod]
    [DataRow("en", "How do I register a module?", "Articles/GetStarted", "Help/Module", "Help/RegisterModules")]
    [DataRow("en", "How do I register my modules to a meeting?", "Articles/GetStarted", "Help/RegisterModules")]
    [DataRow("en", "I forgot my password, what can I do?", "PasswordReset", "Articles/FAQ")]
    [DataRow("en", "Why can't I log in?", "Articles/FAQ", "ReasonsForNotAuthorised")]
    [DataRow("en", "How do I get a user account?", "Articles/GetStarted")]
    [DataRow("en", "Where do I find my API key?", "UserSettingsEdit", "ToolsInfo")]
    [DataRow("en", "How can I upload a drawing of my module?", "Help/Module", "Articles/GetStarted")]
    [DataRow("en", "Create a drawing from the module's measures", "Help/Module", "Articles/GetStarted")]
    [DataRow("en", "How do I print waybills?", "Articles/CustomersAndFreights")]
    [DataRow("en", "Why are there no waybills for my station?", "NoWaybills")]
    [DataRow("en", "What is the difference between a variant and a box label?", "Help/Module")]
    [DataRow("en", "Who can see my modules?", "Help/Module")]
    [DataRow("en", "How do I add a freight customer to a station?", "Articles/GetStarted", "Help/StationCustomer")]
    [DataRow("en", "How do I add a member to a group?", "Help/AddGroupMember")]
    [DataRow("en", "Can I withdraw a module after the registration has closed?", "Help/RegisterModules")]
    [DataRow("en", "How do I configure my wiFRED?", "Help/WiFredThrottles")]
    [DataRow("sv", "Hur anmäler jag mina moduler till en träff?", "Articles/GetStarted", "Help/RegisterModules", "Help/RegisterParticipant")]
    [DataRow("sv", "Jag har glömt mitt lösenord", "PasswordReset")]
    [DataRow("sv", "Hur lägger jag till en godskund?", "Articles/GetStarted", "Articles/CustomersAndFreights")]
    [DataRow("sv", "Hur skriver jag ut fraktsedlar?", "Articles/CustomersAndFreights")]
    [DataRow("de", "Wie melde ich mich zu einem Treffen an?", "Articles/GetStarted", "Help/RegisterParticipant")]
    [DataRow("de", "Wie kann ich Frachtbriefe drucken?", "Articles/CustomersAndFreights")]
    [DataRow("da", "Hvordan nulstiller jeg min adgangskode?", "PasswordReset")]
    [DataRow("nb", "Hvordan skriver jeg ut fraktbrev?", "Articles/CustomersAndFreights")]
    public async Task PageThatAnswersIsAmongTheFirstThree(string language, string question, params string[] pageIds)
    {
        var target = new ContentSearchService(new ContentService(new NoHttpClientFactory(), Path.Combine(AppContext.BaseDirectory, "Content", "Markdown")));

        var actual = await target.SearchAsync(question, language, limit: 3);

        Assert.IsTrue(actual.Any(h => pageIds.Contains(h.PageId)), $"Found: {string.Join(", ", actual.Select(h => $"{h.PageId} ({h.Section})"))}");
        Console.WriteLine($"{question} => {string.Join(" | ", actual.Select(h => $"{h.PageId} ({h.Section})"))}");
    }

    private sealed class NoHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => throw new NotSupportedException();
    }
}
