using System.Text;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Endpoints;

/// <summary>
/// Module Draw's catalogue as a file to save: <c>GET /app/catalogue?scale=...&amp;country=...</c>, from the administration page.
/// </summary>
/// <remarks>
/// Part of <see cref="AppEndpoints"/> (signed in, read only), and only for global administrators (<see cref="AppPolicyNames.GlobalAdmin"/>).
/// The same catalogue as <c>GET /api/catalogue</c> gives Module Draw with an API key, limited in the same way, but as an attachment
/// named as Module Draw names catalogue files (<c>.catalogue.json</c>).
/// </remarks>
public static class CatalogueDownloadEndpoint
{
    public const string Route = "catalogue";
    public const string Url = $"{AppEndpoints.Prefix}/{Route}";

    extension(IEndpointRouteBuilder endpoints)
    {
        public RouteHandlerBuilder MapCatalogueDownload() =>
            endpoints.MapGet(Route, DownloadAsync).RequireAuthorization(AppPolicyNames.GlobalAdmin);
    }

    private static async Task<IResult> DownloadAsync(string? scale, string? country, HttpContext context, ICatalogueSource source)
    {
        var content = await source.CatalogueFileAsync(scale, country);
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.File(Encoding.UTF8.GetBytes(content), "application/json", FileName(scale, country));
    }

    /// <summary>The file name: ModulesRegistry, then the scale and the country when the catalogue is limited to them.</summary>
    public static string FileName(string? scale, string? country)
    {
        var parts = new[] { "ModulesRegistry", Cleaned(scale), Cleaned(country)?.ToUpperInvariant() }.Where(part => part is not null);
        return $"{string.Join('-', parts)}.catalogue.json";

        static string? Cleaned(string? text) => new string([.. (text ?? string.Empty).Where(char.IsAsciiLetterOrDigit)]).OrNullIfEmpty;
    }
}

/// <summary>
/// The catalogue file. Separated from <see cref="CatalogueDownloadEndpoint"/> so the endpoint can be tested without a database.
/// </summary>
public interface ICatalogueSource
{
    Task<string> CatalogueFileAsync(string? scale, string? country);
}

public sealed class CatalogueSource(ModuleCatalogueService catalogueService) : ICatalogueSource
{
    public Task<string> CatalogueFileAsync(string? scale, string? country) => catalogueService.CatalogueFileAsync(scale, country);
}