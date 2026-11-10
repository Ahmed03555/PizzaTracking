using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Domain.UnitTests;

/// <summary>Order lifecycle rules (docs §5.4) - the most important business logic.</summary>
public class OrderTests
{
    private static readonly DateTime Now = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Order NewOrder(OrderStatus status = OrderStatus.Pending)
    {
        var order = Order.Create(
            Guid.NewGuid(), "PZ-1", "Street 1", null, null, null,
            new[] { OrderItem.Snapshot(Guid.NewGuid(), "Margherita", 8m, 2) }, Now).Value;
        order.Status = status;
        return order;
    }

    [Fact]
    public void Create_calculates_total_on_the_server()
    {
        var items = new[]
        {
            OrderItem.Snapshot(Guid.NewGuid(), "Margherita", 8.00m, 2),
            OrderItem.Snapshot(Guid.NewGuid(), "Pepperoni", 9.50m, 1)
        };

        var result = Order.Create(Guid.NewGuid(), "PZ-1", "Street 1", null, null, null, items, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(25.50m, result.Value.TotalAmount);
        Assert.Equal(OrderStatus.Pending, result.Value.Status);
    }

    [Fact]
    public void Create_fails_without_items()
    {
        var result = Order.Create(Guid.NewGuid(), "PZ-1", "Street 1", null, null, null, Array.Empty<OrderItem>(), Now);

        Assert.True(result.IsFailure);
        Assert.Equal(OrderErrors.EmptyOrder, result.Error);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Preparing, OrderStatus.Ready)]
    [InlineData(OrderStatus.Ready, OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Delivered)]
    public void Allowed_transitions_succeed(OrderStatus from, OrderStatus to)
    {
        var order = NewOrder(from);

        var result = order.ChangeStatus(to, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(to, order.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Ready)]          // skipping steps
    [InlineData(OrderStatus.Preparing, OrderStatus.Confirmed)]    // going back
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]    // terminal
    [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed)]    // terminal
    [InlineData(OrderStatus.Ready, OrderStatus.Delivered)]        // must go out for delivery first
    public void Invalid_transitions_fail_and_keep_status(OrderStatus from, OrderStatus to)
    {
        var order = NewOrder(from);

        var result = order.ChangeStatus(to, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("Order.InvalidTransition", result.Error.Code);
        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void ChangeStatus_sets_matching_timestamp()
    {
        var order = NewOrder(OrderStatus.Pending);

        order.ChangeStatus(OrderStatus.Confirmed, Now);

        Assert.Equal(Now, order.ConfirmedAt);
    }

    [Fact]
    public void Customer_can_cancel_only_own_pending_order()
    {
        var order = NewOrder(OrderStatus.Pending);

        Assert.Equal(OrderErrors.NotFound, order.CancelByCustomer(Guid.NewGuid(), Now, null).Error);
        Assert.True(order.CancelByCustomer(order.CustomerId, Now, "changed my mind").IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Customer_cannot_cancel_after_confirmation()
    {
        var order = NewOrder(OrderStatus.Confirmed);

        var result = order.CancelByCustomer(order.CustomerId, Now, null);

        Assert.Equal(OrderErrors.CannotCancel, result.Error);
    }
}
