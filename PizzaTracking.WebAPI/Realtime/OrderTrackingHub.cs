using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Features.Orders.Queries.CanAccessOrder;
using PizzaTracking.WebAPI.Services;

namespace PizzaTracking.WebAPI.Realtime;

/// <summary>
/// Thin transport (docs §14): no business logic here. Authorization of group joins is a
/// MediatR query so the rule lives in the Application layer.
/// Route: /hubs/order-tracking (JWT via access_token query string).
/// </summary>
[Authorize]
public sealed class OrderTrackingHub(ISender sender, CurrentUser currentUser, ILogger<OrderTrackingHub> logger)
    : Hub<IOrderTrackingClient>
{
    public const string Route = "/hubs/order-tracking";
    public const string AdminsGroup = "admins";

    public static string OrderGroup(Guid orderId) => $"order-{orderId}";
    public static string DriverGroup(Guid driverId) => $"driver-{driverId}";

    public override async Task OnConnectedAsync()
    {
        currentUser.Use(Context.User!);

        if (currentUser.IsInRole(Roles.Admin))
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);

        if (currentUser.IsInRole(Roles.Driver) && currentUser.DriverId is { } driverId)
            await Groups.AddToGroupAsync(Context.ConnectionId, DriverGroup(driverId));

        await base.OnConnectedAsync();
    }

    /// <summary>Client subscribes to live updates of ONE order (server verifies ownership).</summary>
    public async Task JoinOrderGroup(Guid orderId)
    {
        currentUser.Use(Context.User!);

        var allowed = await sender.Send(new CanAccessOrderQuery(orderId), Context.ConnectionAborted);
        if (allowed.IsFailure || !allowed.Value)
        {
            logger.LogWarning("User {UserId} denied joining order group {OrderId}", currentUser.UserId, orderId);
            throw new HubException("Order not found.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, OrderGroup(orderId));
    }

    public Task LeaveOrderGroup(Guid orderId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, OrderGroup(orderId));
}
