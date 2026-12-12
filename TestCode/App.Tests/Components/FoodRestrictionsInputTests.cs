using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ModulesRegistry.Components;
using ModulesRegistry.Data;

namespace ModulesRegistry.AppTests.Components;

/// <summary>The checkboxes for a person's food restrictions: one for each, checked as stored, that post the value to store.</summary>
[TestClass]
public sealed class FoodRestrictionsInputTests
{
    [TestMethod]
    public async Task TheCheckedBoxesPostTheStoredValue()
    {
        const int stored = (int)(FoodRestrictions.GlutenFree | FoodRestrictions.Vegan);
        var boxes = Regex.Matches(await RenderAsync(stored), "<input type=\"checkbox\"[^>]* name=\"FoodRestrictions\" value=\"(\\d+)\"( checked)?");

        Assert.HasCount(Enum.GetValues<FoodRestrictions>().Length - 1, boxes);
        Assert.AreEqual(stored, boxes.Where(box => box.Groups[2].Success).Select(box => box.Groups[1].Value).ToFoodRestrictionsValue());
    }

    private static async Task<string> RenderAsync(int value)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(FoodRestrictionsInput.Value)] = value });
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<FoodRestrictionsInput>(parameters)).ToHtmlString());
    }
}