using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.ExternalServices;

/// <summary>
/// OpenStreetMap Nominatim adapter (free, no API key). Typed HttpClient registered with
/// a resilience pipeline (attempt timeout + total timeout + retry + circuit breaker),
/// see DependencyInjection. Any failure returns null → the order simply has no coordinates yet.
/// </summary>
internal sealed class NominatimGeocodingService(
    HttpClient http,
    IOptions<GeocodingOptions> options,
    ILogger<NominatimGeocodingService> logger) : IGeocodingService
{
    public async Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct = default)
    {
        var settings = options.Value;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(address))
            return null;

        var url = $"search?format=jsonv2&limit=1&q={Uri.EscapeDataString(address)}";
        if (!string.IsNullOrWhiteSpace(settings.CountryCodes))
            url += $"&countrycodes={Uri.EscapeDataString(settings.CountryCodes)}";

        try
        {
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Geocoding returned {StatusCode}", (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength() == 0)
                return null;

            var first = json.RootElement[0];
            var lat = double.Parse(first.GetProperty("lat").GetString()!, CultureInfo.InvariantCulture);
            var lon = double.Parse(first.GetProperty("lon").GetString()!, CultureInfo.InvariantCulture);
            return new GeoPoint(lat, lon);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or FormatException
                                       or Polly.Timeout.TimeoutRejectedException or Polly.CircuitBreaker.BrokenCircuitException)
        {
            logger.LogWarning(ex, "Geocoding failed or timed out");
            return null;
        }
    }
}
