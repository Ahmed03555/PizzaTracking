namespace PizzaTracking.Infrastructure.Images;

/// <summary>"Storage" + "Cdn" configuration.</summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Physical folder for public files (relative paths are resolved from the content root).</summary>
    public string WebRoot { get; init; } = "wwwroot";

    /// <summary>
    /// Public base URL of the CDN that fronts our static files (e.g. https://cdn.pizzatracking.com).
    /// Empty → files are served by the API/nginx itself.
    /// </summary>
    public string? CdnBaseUrl { get; init; }

    /// <summary>
    /// Widths generated for every pizza image (responsive srcset). Empty → 400 and 800.
    /// (No default values here: the configuration binder APPENDS to existing arrays.)
    /// </summary>
    public int[] ImageWidths { get; init; } = Array.Empty<int>();

    public int WebpQuality { get; init; } = 80;
}
