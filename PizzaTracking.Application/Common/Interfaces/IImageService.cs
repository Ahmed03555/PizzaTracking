namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>Image storage + optimisation (resize and convert to WebP).</summary>
public interface IImageService
{
    /// <summary>Saves the raw upload to a temp location and returns its path. Fast.</summary>
    /// <summary>Reads only the header. The stream position is reset.</summary>
    bool IsSupportedImage(Stream content);

    Task<string> SaveTemporaryAsync(Stream content, string fileExtension, CancellationToken ct = default);

    /// <summary>
    /// Slow (CPU heavy) → always run from a background job. Produces resized WebP variants
    /// and returns the relative URL of the main image (e.g. "images/pizzas/{id}-800.webp").
    /// </summary>
    Task<string> OptimizePizzaImageAsync(string temporaryPath, Guid pizzaId, CancellationToken ct = default);
}

/// <summary>Turns a stored relative path into a public URL (CDN host when configured).</summary>
public interface IAssetUrlResolver
{
    string? Resolve(string? relativePath);
}
