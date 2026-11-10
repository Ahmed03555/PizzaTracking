namespace PizzaTracking.Application.Common.Interfaces;

public sealed record GeoPoint(double Latitude, double Longitude);

/// <summary>
/// External map API (OpenStreetMap Nominatim by default). The implementation has a strict
/// timeout + retry/circuit-breaker so a slow provider can never block our requests.
/// </summary>
public interface IGeocodingService
{
    Task<GeoPoint?> GeocodeAsync(string address, CancellationToken ct = default);
}
