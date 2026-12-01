using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ModulesRegistry.Components;

namespace ModulesRegistry.AppTests.Components;

/// <summary>
/// <see cref="ExcludingNavLink"/>: the menu item of the module standards is active on their pages, but not on the end profiles' pages
/// under the same address, which have their own menu item.
/// </summary>
[TestClass]
public sealed class ExcludingNavLinkTests
{
    [TestMethod]
    [DataRow("http://localhost/ModuleStandards")]
    [DataRow("http://localhost/ModuleStandards/12/Edit")]
    [DataRow("http://localhost/ModuleStandards/12/Links/3/Edit")]
    [DataRow("http://localhost/modulestandards/EndProfilesX")]
    public async Task IsActiveOnTheStandardsPages(string uri)
    {
        Assert.Contains("active", await RenderAsync(uri));
    }

    [TestMethod]
    [DataRow("http://localhost/ModuleStandards/EndProfiles")]
    [DataRow("http://localhost/ModuleStandards/EndProfiles/5/Edit")]
    [DataRow("http://localhost/modulestandards/endprofiles?scale=3")]
    [DataRow("http://localhost/Modules")]
    public async Task IsNotActiveElsewhere(string uri)
    {
        Assert.DoesNotContain("active", await RenderAsync(uri));
    }

    private static async Task<string> RenderAsync(string uri)
    {
        var services = new ServiceCollection();
        services.AddSingleton<NavigationManager>(new TestNavigationManager(uri));
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["href"] = "ModuleStandards",
                [nameof(ExcludingNavLink.Except)] = "ModuleStandards/EndProfiles",
            });
            var output = await renderer.RenderComponentAsync<ExcludingNavLink>(parameters);
            return output.ToHtmlString();
        });
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager(string uri) => Initialize("http://localhost/", uri);
    }
}