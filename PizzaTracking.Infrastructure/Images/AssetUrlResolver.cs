using Microsoft.Extensions.Options;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.Images;

/// <summary>
/// DB stores only relative paths ("images/pizzas/x.webp"). At read time we prefix the CDN host,
/// so switching CDN (or turning it off) is a config change - no data migration.
/// </summary>
internal sealed class AssetUrlResolver(IOptions<StorageOptions> options) : IAssetUrlResolver
{
    private readonly string _baseUrl = (options.Value.CdnBaseUrl ?? string.Empty).TrimEnd('/');

    public string? Resolve(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        if (relativePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            relativePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return relativePath;

        return $"{_baseUrl}/{relativePath.TrimStart('/')}";
    }
}
