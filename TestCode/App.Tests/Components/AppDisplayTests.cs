using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ModulesRegistry.Components;
using ModulesRegistry.Resources;

namespace ModulesRegistry.AppTests.Components;

/// <summary>
/// <see cref="AppDisplay"/>'s copy button: a plain button with the value in <c>data-copy-text</c>, which the click listener in
/// App.razor copies to the clipboard (every page is static SSR).
/// </summary>
[TestClass]
public sealed class AppDisplayTests
{
    private const string Key = "0f8fad5b-d9cb-469f-a165-70867728950e";

    [TestMethod]
    public async Task CopyButtonHasTheValueToCopy()
    {
        var html = await RenderAsync(Key, hasCopyButton: true);
        Assert.Contains($"data-copy-text=\"{Key}\"", html);
        Assert.Contains("data-copied=\"Copied\"", html);
        Assert.Contains("title=\"CopyToClipboard\"", html);
    }

    [TestMethod]
    public async Task NoCopyButtonUnlessAskedFor()
    {
        var html = await RenderAsync(Key, hasCopyButton: false);
        Assert.Contains(Key, html);
        Assert.DoesNotContain("data-copy-text", html);
    }

    [TestMethod]
    public async Task NoCopyButtonWithoutValue()
    {
        var html = await RenderAsync("", hasCopyButton: true);
        Assert.DoesNotContain("data-copy-text", html);
    }

    private static async Task<string> RenderAsync(string value, bool hasCopyButton)
    {
        var services = new ServiceCollection()
            .AddSingleton<IStringLocalizer<Strings>, KeyLocalizer>()
            .BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(AppDisplay.Label)] = "ApiKey",
                [nameof(AppDisplay.Value)] = value,
                [nameof(AppDisplay.HasCopyButton)] = hasCopyButton,
            });
            var output = await renderer.RenderComponentAsync<AppDisplay>(parameters);
            return output.ToHtmlString();
        });
    }

    /// <summary>Answers with the key itself, so the test sees which texts are used.</summary>
    private sealed class KeyLocalizer : IStringLocalizer<Strings>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}