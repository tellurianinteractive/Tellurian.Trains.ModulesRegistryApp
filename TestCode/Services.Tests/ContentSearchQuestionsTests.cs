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
    [DataRow("en", "How do I register a module?", "Articles/GetStarted", "Help/Module", "Help/RegisterModules", "Articles/HowTo")]
    [DataRow("en", "How do I register my modules to a meeting?", "Articles/GetStarted", "Help/RegisterModules", "Articles/HowTo")]
    [DataRow("en", "I forgot my password, what can I do?", "PasswordReset", "Articles/FAQ", "Articles/HowTo")]
    [DataRow("en", "Why can't I log in?", "Articles/FAQ", "ReasonsForNotAuthorised")]
    [DataRow("en", "How do I get a user account?", "Articles/GetStarted")]
    [DataRow("en", "Where do I find my API key?", "UserSettingsRights", "ToolsInfo", "Articles/HowTo")]
    [DataRow("en", "How can I upload a drawing of my module?", "Help/Module", "Articles/GetStarted", "Articles/HowTo")]
    [DataRow("en", "Create a drawing from the module's measures", "Help/Module", "Articles/GetStarted", "Articles/HowTo")]
    [DataRow("en", "How do I print waybills?", "Articles/CustomersAndFreights", "Articles/HowTo")]
    [DataRow("en", "Why are there no waybills for my station?", "NoWaybills")]
    [DataRow("en", "What is the difference between a variant and a box label?", "Help/Module")]
    [DataRow("en", "Who can see my modules?", "Help/Module")]
    [DataRow("en", "How do I add a freight customer to a station?", "Articles/GetStarted", "Help/StationCustomer", "Articles/HowTo")]
    [DataRow("en", "How do I add a member to a group?", "Help/AddGroupMember")]
    [DataRow("en", "Can I withdraw a module after the registration has closed?", "Help/RegisterModules")]
    [DataRow("en", "How do I configure my wiFRED?", "Help/WiFredThrottles")]
    [DataRow("sv", "Hur anmäler jag mina moduler till en träff?", "Articles/GetStarted", "Help/RegisterModules", "Help/RegisterParticipant", "Articles/HowTo")]
    [DataRow("sv", "Jag har glömt mitt lösenord", "PasswordReset", "Articles/HowTo")]
    [DataRow("sv", "Hur lägger jag till en godskund?", "Articles/GetStarted", "Articles/CustomersAndFreights", "Articles/HowTo")]
    [DataRow("sv", "Hur skriver jag ut fraktsedlar?", "Articles/CustomersAndFreights", "Articles/HowTo")]
    [DataRow("de", "Wie melde ich mich zu einem Treffen an?", "Articles/GetStarted", "Help/RegisterParticipant", "Articles/HowTo")]
    [DataRow("de", "Wie kann ich Frachtbriefe drucken?", "Articles/CustomersAndFreights", "Articles/HowTo")]
    [DataRow("da", "Hvordan nulstiller jeg min adgangskode?", "PasswordReset", "Articles/HowTo")]
    [DataRow("nb", "Hvordan skriver jeg ut fraktbrev?", "Articles/CustomersAndFreights", "Articles/HowTo")]
    [DataRow("en", "How do I add a new module?", "Articles/HowTo")]
    [DataRow("en", "How do I transfer my module to another person?", "Articles/HowTo")]
    [DataRow("en", "How do I delete a module?", "Articles/HowTo")]
    [DataRow("en", "Can someone else help me edit my modules?", "Articles/HowTo")]
    [DataRow("en", "How do I create a meeting?", "Articles/HowTo")]
    [DataRow("en", "How do I print name badges?", "Articles/HowTo")]
    [DataRow("en", "How do I add my locomotives?", "Articles/HowTo")]
    [DataRow("en", "How do I cancel my registration for a meeting?", "Articles/HowTo")]
    [DataRow("sv", "Hur lägger jag till en ny modul?", "Articles/HowTo")]
    [DataRow("sv", "Hur överför jag en modul till någon annan?", "Articles/HowTo")]
    [DataRow("de", "Wie lösche ich ein Modul?", "Articles/HowTo")]
    [DataRow("da", "Hvordan tilføjer jeg et nyt modul?", "Articles/HowTo")]
    [DataRow("nb", "Hvordan sletter jeg en modul?", "Articles/HowTo")]
    [DataRow("sv", "Vem kan se mina moduler?", "Help/Module")]
    [DataRow("sv", "Vad är skillnaden mellan variant och lådetikett?", "Help/Module")]
    [DataRow("de", "Wer kann meine Module sehen?", "Help/Module")]
    [DataRow("da", "Hvad er en region?", "Help/Regions")]
    [DataRow("nb", "Hva betyr maks togsett lengde?", "Help/StationCustomer")]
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
