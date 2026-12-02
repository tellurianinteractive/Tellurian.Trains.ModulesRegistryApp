using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Resources;
using ModulesRegistry.Security;
using ModulesRegistry.Shared;

namespace ModulesRegistry.AppTests.Components;

/// <summary>
/// The menu item Administration is shown to global administrators only, also not to country administrators.
/// </summary>
[TestClass]
public sealed class NavMenuTests
{
    private const string AdministrationLink = "href=\"Administration\"";

    [TestMethod]
    public async Task AGlobalAdministratorSeesAdministration()
    {
        Assert.Contains(AdministrationLink, await RenderAsync(new Claim(AppClaimTypes.GlobalAdministrator, "True")));
    }

    [TestMethod]
    public async Task ACountryAdministratorDoesNotSeeAdministration()
    {
        var html = await RenderAsync(new Claim(AppClaimTypes.CountryAdministrator, "True"));
        Assert.DoesNotContain(AdministrationLink, html);
        Assert.Contains("href=\"admin/users\"", html, "The country administrator's own items are there.");
    }

    [TestMethod]
    public async Task AUserDoesNotSeeAdministration()
    {
        Assert.DoesNotContain(AdministrationLink, await RenderAsync());
    }

    private static async Task<string> RenderAsync(params Claim[] roleClaims)
    {
        var services = new ServiceCollection();
        services.AddLogging().AddAuthorizationCore();
        services.AddAuthorizationPolicies();
        services.AddSingleton<IStringLocalizer<Strings>, KeyLocalizer>();
        services.AddSingleton<AppService>();
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
        Claim[] claims = [new(AppClaimTypes.UserId, "10"), new(AppClaimTypes.CountryId, "1"), new(AppClaimTypes.LastTermsOfUseAcceptTime, "2026-01-10"), .. roleClaims];
        var state = Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))));
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            RenderFragment menu = builder =>
            {
                builder.OpenComponent<CascadingValue<Task<AuthenticationState>>>(0);
                builder.AddComponentParameter(1, nameof(CascadingValue<>.Value), state);
                builder.AddComponentParameter(2, nameof(CascadingValue<>.ChildContent), (RenderFragment)(child =>
                {
                    child.OpenComponent<NavMenu>(0);
                    child.CloseComponent();
                }));
                builder.CloseComponent();
            };
            var output = await renderer.RenderComponentAsync<FragmentHost>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(FragmentHost.Content)] = menu }));
            return output.ToHtmlString();
        });
    }

    private sealed class FragmentHost : ComponentBase
    {
        [Parameter] public RenderFragment? Content { get; set; }
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) => builder.AddContent(0, Content);
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("http://localhost/", "http://localhost/");
    }

    private sealed class KeyLocalizer : IStringLocalizer<Strings>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}