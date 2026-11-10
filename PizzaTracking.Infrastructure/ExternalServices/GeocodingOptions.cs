namespace PizzaTracking.Infrastructure.ExternalServices;

public sealed class GeocodingOptions
{
    public const string SectionName = "Geocoding";

    public bool Enabled { get; init; } = true;
    public string BaseUrl { get; init; } = "https://nominatim.openstreetmap.org/";

    /// <summary>Max time for ONE attempt. A slow provider must never hold our threads.</summary>
    public int AttemptTimeoutSeconds { get; init; } = 3;

    /// <summary>Max time for all attempts together (retries included).</summary>
    public int TotalTimeoutSeconds { get; init; } = 8;

    /// <summary>Optional country filter (ISO codes, e.g. "eg").</summary>
    public string? CountryCodes { get; init; }
}
