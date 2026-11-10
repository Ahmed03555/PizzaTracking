using Microsoft.AspNetCore.SignalR;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.WebAPI.Realtime;

/// <summary>
/// Implements the Application port with SignalR. With the Redis backplane, a message sent from
/// instance #1 also reaches clients connected to instance #2/#3 behind the load balancer.
/// A failed push is logged but never fails the (already committed) business operation.
/// </summary>
internal sealed class SignalRRealtimeNotifier(
    IHubContext<OrderTrackingHub, IOrderTrackingClient> hub,
    ILogger<SignalRRealtimeNotifier> logger) : IRealtimeNotifier
{
    public Task OrderCreatedAsync(Guid orderId, string orderNumber, decimal total, DateTime createdAt, CancellationToken ct = default) =>
        SafeSendAsync(nameof(OrderCreatedAsync), () =>
            hub.Clients.Group(OrderTrackingHub.AdminsGroup)
                .OrderCreated(new OrderCreatedMessage(orderId, orderNumber, total, createdAt)));

    public Task OrderStatusChangedAsync(Guid orderId, OrderStatus status, DateTime changedAt, string? reason = null, CancellationToken ct = default) =>
        SafeSendAsync(nameof(OrderStatusChangedAsync), () =>
            hub.Clients.Groups(OrderTrackingHub.OrderGroup(orderId), OrderTrackingHub.AdminsGroup)
                .OrderStatusChanged(new OrderStatusChangedMessage(orderId, status, changedAt, reason)));

    public Task DriverAssignedAsync(Guid orderId, Guid driverId, string driverName, CancellationToken ct = default) =>
        SafeSendAsync(nameof(DriverAssignedAsync), () =>
            hub.Clients.Groups(
                    OrderTrackingHub.OrderGroup(orderId),
                    OrderTrackingHub.DriverGroup(driverId),
                    OrderTrackingHub.AdminsGroup)
                .DriverAssigned(new DriverAssignedMessage(orderId, driverId, driverName)));

    public Task DriverLocationUpdatedAsync(Guid orderId, double latitude, double longitude, DateTime recordedAt, CancellationToken ct = default) =>
        SafeSendAsync(nameof(DriverLocationUpdatedAsync), () =>
            hub.Clients.Group(OrderTrackingHub.OrderGroup(orderId))
                .DriverLocationUpdated(new DriverLocationMessage(orderId, latitude, longitude, recordedAt)));

    private async Task SafeSendAsync(string operation, Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SignalR push {Operation} failed", operation);
        }
    }
}
