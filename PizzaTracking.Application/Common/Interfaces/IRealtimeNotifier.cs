using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// Real-time port. Handlers never touch SignalR/IHubContext directly (docs §8.7),
/// so they stay unit-testable and the transport can change (push, email...).
/// </summary>
public interface IRealtimeNotifier
{
    Task OrderCreatedAsync(Guid orderId, string orderNumber, decimal total, DateTime createdAt, CancellationToken ct = default);

    Task OrderStatusChangedAsync(Guid orderId, OrderStatus status, DateTime changedAt, string? reason = null, CancellationToken ct = default);

    Task DriverAssignedAsync(Guid orderId, Guid driverId, string driverName, CancellationToken ct = default);

    Task DriverLocationUpdatedAsync(Guid orderId, double latitude, double longitude, DateTime recordedAt, CancellationToken ct = default);
}
