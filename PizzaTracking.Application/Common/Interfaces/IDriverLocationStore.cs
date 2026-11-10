namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>Latest GPS point of a delivery. Lives in Redis (overwritten every ~5 s), NOT in SQL.</summary>
public sealed record DriverLocation(double Latitude, double Longitude, DateTime RecordedAt, DateTime? PersistedAt);

public interface IDriverLocationStore
{
    Task<DriverLocation?> GetAsync(Guid orderId, CancellationToken ct = default);

    Task SetAsync(Guid orderId, DriverLocation location, CancellationToken ct = default);

    Task RemoveAsync(Guid orderId, CancellationToken ct = default);
}
