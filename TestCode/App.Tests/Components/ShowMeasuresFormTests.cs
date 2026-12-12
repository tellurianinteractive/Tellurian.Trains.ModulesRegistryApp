using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ModulesRegistry.Components;

namespace ModulesRegistry.AppTests.Components;

/// <summary>The choice to show a drawing with or without measures, in the address of the drawing pages.</summary>
[TestClass]
public sealed class ShowMeasuresFormTests
{
    [TestMethod]
    [DataRow(null, null, true, DisplayName = "The page without a choice")]
    [DataRow(false, null, false, DisplayName = "The form sent with the checkbox unchecked")]
    [DataRow(false, true, true, DisplayName = "The form sent with the checkbox checked")]
    public void TheMeasuresAreShownUnlessTurnedOff(bool? measures, bool? show, bool expected) =>
        Assert.AreEqual(expected, ShowMeasuresForm.AreMeasuresShown(measures, show));

    [TestMethod]
    public async Task TheCheckboxShowsTheChoiceAndIsSentWithAnotherNameThanTheHiddenField()
    {
        var shown = await RenderAsync(isShown: true);
        var hidden = await RenderAsync(isShown: false);

        Assert.Contains(" checked", shown);
        Assert.DoesNotContain(" checked", hidden);
        Assert.Contains("type=\"hidden\" name=\"measures\" value=\"false\"", hidden);
        Assert.Contains("name=\"show\" value=\"true\"", hidden);
    }

    private static async Task<string> RenderAsync(bool isShown)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(ShowMeasuresForm.IsShown)] = isShown });
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<ShowMeasuresForm>(parameters)).ToHtmlString());
    }
}
