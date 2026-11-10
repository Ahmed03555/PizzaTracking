using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PizzaTracking.Application.Common.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace PizzaTracking.Infrastructure.Images;

/// <summary>
/// Converts uploads to WebP (≈25-35 % smaller than JPEG at the same quality) in several widths.
/// File names contain a version stamp → they can be cached forever ("immutable") by browsers and the CDN.
/// AVIF is produced on the fly by the Next.js image optimizer for browsers that support it.
/// </summary>
internal sealed class ImageSharpImageService(IOptions<StorageOptions> options, IHostEnvironment env) : IImageService
{
    private const string PizzaFolder = "images/pizzas";

    private readonly StorageOptions _options = options.Value;

    private string WebRoot => Path.IsPathRooted(_options.WebRoot)
        ? _options.WebRoot
        : Path.Combine(env.ContentRootPath, _options.WebRoot);

    public async Task<string> SaveTemporaryAsync(Stream content, string fileExtension, CancellationToken ct = default)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "pizzatracking-uploads");
        Directory.CreateDirectory(tempDir);

        var path = Path.Combine(tempDir, $"{Guid.NewGuid():N}{fileExtension.ToLowerInvariant()}");
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
        return path;
    }

    public async Task<string> OptimizePizzaImageAsync(string temporaryPath, Guid pizzaId, CancellationToken ct = default)
    {
        var folder = Path.Combine(WebRoot, PizzaFolder);
        Directory.CreateDirectory(folder);

        var version = DateTime.UtcNow.Ticks.ToString("x");
        var encoder = new WebpEncoder { Quality = _options.WebpQuality, Method = WebpEncodingMethod.Level4 };
        string? mainRelative = null;

        try
        {
            using var image = await Image.LoadAsync(temporaryPath, ct);
            image.Mutate(x => x.AutoOrient()); // respect EXIF rotation from phones

            int[] widths = _options.ImageWidths is { Length: > 0 } configured ? configured : [400, 800];

            foreach (var width in widths.Distinct().Order())
            {
                var fileName = $"{pizzaId:N}-{version}-{width}.webp";

                // Never upscale: small images are only re-encoded.
                using var resized = image.Width > width
                    ? image.Clone(x => x.Resize(width, 0)) // height 0 → keep aspect ratio
                    : image.Clone(_ => { });

                // Strip metadata (smaller files, no GPS leaks).
                resized.Metadata.ExifProfile = null;
                resized.Metadata.IptcProfile = null;
                resized.Metadata.XmpProfile = null;

                await resized.SaveAsWebpAsync(Path.Combine(folder, fileName), encoder, ct);
                mainRelative = $"{PizzaFolder}/{fileName}"; // largest width wins
            }
        }
        finally
        {
            File.Delete(temporaryPath);
        }

        return mainRelative ?? throw new InvalidOperationException("No image widths configured.");
    }
}
