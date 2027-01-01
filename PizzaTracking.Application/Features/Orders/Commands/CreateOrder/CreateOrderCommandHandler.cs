using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Application.Common.Diagnostics;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Orders.Commands.CreateOrder;

/// <summary>
/// Flow (docs §8.4): load cart → validate pizzas → snapshot prices → save Order + Items + clear cart
/// in ONE SaveChanges (= one transaction) → notify admins AFTER commit → geocode in background.
/// </summary>
internal sealed class CreateOrderCommandHandler(
    IApplicationDbContext db,
    ICurrentUser user,
    IRealtimeNotifier notifier,
    IBackgroundTaskQueue jobs,
    TimeProvider clock) : ICommandHandler<CreateOrderCommand, CreateOrderResponse>
{
    public async Task<Result<CreateOrderResponse>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var customerId = user.RequiredUserId;
        var now = clock.GetUtcNow().UtcDateTime;

        // ONE query: cart lines + current pizza data (projection, no tracking, no N+1).
        var lines = await db.CartItems
            .AsNoTracking()
            .Where(i => i.Cart.UserId == customerId)
            .Select(i => new
            {
                i.Id,
                i.PizzaId,
                i.Quantity,
                PizzaName = i.Pizza.Name,
                i.Pizza.Price,
                IsAvailable = i.Pizza.IsAvailable && i.Pizza.Category.IsActive
            })
            .ToListAsync(cancellationToken);

        if (lines.Count == 0)
            return OrderErrors.EmptyCart;

        if (lines.Any(l => !l.IsAvailable))
            return PizzaErrors.NotAvailable;

        var items = lines
            .Select(l => OrderItem.Snapshot(l.PizzaId, l.PizzaName, l.Price, l.Quantity))
            .ToList();

        var created = Order.Create(
            customerId,
            OrderNumberGenerator.Next(now),
            request.DeliveryAddress,
            request.Latitude,
            request.Longitude,
            request.Notes?.Trim(),
            items,
            now);

        if (created.IsFailure)
            return created.Error;

        var order = created.Value;
        db.Orders.Add(order);

        // Delete cart lines via key-only stubs → no extra SELECT, same transaction as the INSERTs.
        db.CartItems.RemoveRange(lines.Select(l => new CartItem { Id = l.Id }));

        // Double click / two tabs: the second request finds the cart rows already deleted -> 409, no duplicate order.
        var saved = await db.SaveChangesWithConcurrencyAsync(OrderErrors.ConcurrencyConflict, cancellationToken);
        if (saved.IsFailure)
            return saved.Error;
        ApplicationDiagnostics.OrdersCreated.Add(1);

        // After commit: never announce data that failed to save.
        await notifier.OrderCreatedAsync(order.Id, order.OrderNumber, order.TotalAmount, order.CreatedAt, cancellationToken);

        if (order.DeliveryLatitude is null)
            await QueueGeocodingAsync(order.Id, order.DeliveryAddress, cancellationToken);

        return new CreateOrderResponse(order.Id, order.OrderNumber, order.TotalAmount);
    }

    /// <summary>External map API can be slow → never inside the request.</summary>
    private ValueTask QueueGeocodingAsync(Guid orderId, string address, CancellationToken ct) =>
        jobs.QueueAsync($"geocode-order:{orderId}", async (services, token) =>
        {
            var point = await services.GetRequiredService<IGeocodingService>().GeocodeAsync(address, token);
            if (point is null) return;

            await services.GetRequiredService<IApplicationDbContext>().Orders
                .Where(o => o.Id == orderId && o.DeliveryLatitude == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.DeliveryLatitude, (double?)point.Latitude)
                    .SetProperty(o => o.DeliveryLongitude, (double?)point.Longitude), token);
        }, ct, JobLane.Slow);
}
