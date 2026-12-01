using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace ModulesRegistry.Components;

/// <summary>
/// A <see cref="NavLink"/> that isn't active under the address <see cref="Except"/>, which has its own menu item, such as the module
/// standards and the end profiles under them (ModuleStandards and ModuleStandards/EndProfiles).
/// </summary>
public sealed class ExcludingNavLink : NavLink
{
    [Inject] private NavigationManager Navigator { get; set; } = default!;

    /// <summary>The address, relative to the base address, under which this link isn't active.</summary>
    [Parameter, EditorRequired] public string Except { get; set; } = string.Empty;

    protected override bool ShouldMatch(string uriAbsolute) =>
        base.ShouldMatch(uriAbsolute) && !IsUnder(uriAbsolute, Navigator.ToAbsoluteUri(Except).AbsoluteUri);

    private static bool IsUnder(string uri, string prefix) =>
        uri.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
        (uri.Length == prefix.Length || uri[prefix.Length] is '/' or '?' or '#');
}