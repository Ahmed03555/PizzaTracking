using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PizzaTracking.Application.Common.Interfaces;
using SkiaSharp;

namespace PizzaTracking.Infrastructure.Images;

/// <summary>
/// Converts uploads to WebP (≈25-35 % smaller than JPEG at the same quality) in several widths,
/// using SkiaSharp (MIT, native Skia → fast). Re-encoding drops EXIF/GPS metadata.
/// File names contain a version stamp → they can be cached forever ("immutable") by browsers and the CDN.
/// AVIF is produced on the fly by the Next.js image optimizer for browsers that support it.
/// </summary>
internal sealed class SkiaImageService(IOptions<StorageOptions> options, IHostEnvironment env) : IImageService
{
    private const string PizzaFolder = "images/pizzas";
    private static readonly int[] DefaultWidths = { 400, 800 };

    private readonly StorageOptions _options = options.Value;

    private string WebRoot => Path.IsPathRooted(_options.WebRoot)
        ? _options.WebRoot
        : Path.Combine(env.ContentRootPath, _options.WebRoot);

    private const long MaxPixels = 40_000_000; // ~40 MP; a tiny file can decode to gigabytes

    public bool IsSupportedImage(Stream content)
    {
        using var data = SKData.Create(content); // copy: SKCodec must not dispose the request stream
        content.Position = 0;
        if (data is null) return false;

        using var codec = SKCodec.Create(data);
        return codec is not null
            && codec.EncodedFormat is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp
            && (long)codec.Info.Width * codec.Info.Height <= MaxPixels;
    }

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
        var widths = _options.ImageWidths is { Length: > 0 } configured ? configured : DefaultWidths;
        string? mainRelative = null;

        try
        {
            using var source = LoadOriented(temporaryPath);

            foreach (var width in widths.Distinct().Order())
            {
                ct.ThrowIfCancellationRequested();
                var fileName = $"{pizzaId:N}-{version}-{width}.webp";

                // Never upscale: small images are only re-encoded.
                var targetWidth = Math.Min(width, source.Width);
                var targetHeight = (int)Math.Round(source.Height * (targetWidth / (double)source.Width));

                using var resized = targetWidth == source.Width
                    ? source.Copy()
                    : source.Resize(new SKImageInfo(targetWidth, targetHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

                using var image = SKImage.FromBitmap(resized);
                using var data = image.Encode(SKEncodedImageFormat.Webp, _options.WebpQuality);

                await using var output = File.Create(Path.Combine(folder, fileName));
                await data.AsStream().CopyToAsync(output, ct);

                mainRelative = $"{PizzaFolder}/{fileName}"; // largest width wins
            }
        }
        finally
        {
            File.Delete(temporaryPath);
        }

        return mainRelative ?? throw new InvalidOperationException("No image widths configured.");
    }

    /// <summary>Decodes the file and applies the EXIF orientation (phone photos are often rotated).</summary>
    private static SKBitmap LoadOriented(string path)
    {
        using var codec = SKCodec.Create(path) ?? throw new InvalidOperationException("Unsupported image format.");
        var bitmap = SKBitmap.Decode(codec) ?? throw new InvalidOperationException("Image could not be decoded.");

        var degrees = codec.EncodedOrigin switch
        {
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0
        };

        if (degrees == 0)
            return bitmap;

        using (bitmap)
            return Rotate(bitmap, degrees);
    }

    private static SKBitmap Rotate(SKBitmap source, int degrees)
    {
        var swap = degrees % 180 != 0;
        var rotated = new SKBitmap(swap ? source.Height : source.Width, swap ? source.Width : source.Height);

        using var canvas = new SKCanvas(rotated);
        canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0);
        return rotated;
    }
}
