using PizzaTracking.Domain.Enums;

namespace PizzaTracking.WebAPI.Realtime;

// ---- Server → client payloads (small on purpose: SignalR sends them to many clients) ----

public sealed record OrderCreatedMessage(Guid OrderId, string OrderNumber, decimal TotalAmount, DateTime CreatedAt);

public sealed record OrderStatusChangedMessage(Guid OrderId, OrderStatus Status, DateTime ChangedAt, string? Reason);

public sealed record DriverAssignedMessage(Guid OrderId, Guid DriverId, string DriverName);

public sealed record DriverLocationMessage(Guid OrderId, double Latitude, double Longitude, DateTime RecordedAt);

/// <summary>
/// Strongly-typed SignalR client: method names are checked by the compiler (no magic strings).
/// The frontend listens with connection.on("OrderStatusChanged", ...).
/// </summary>
public interface IOrderTrackingClient
{
    Task OrderCreated(OrderCreatedMessage message);
    Task OrderStatusChanged(OrderStatusChangedMessage message);
    Task DriverAssigned(DriverAssignedMessage message);
    Task DriverLocationUpdated(DriverLocationMessage message);
}
