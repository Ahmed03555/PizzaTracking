using PizzaTracking.Application.Common.Behaviors;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Commands.CreateOrder;
using PizzaTracking.Application.Features.Orders.Commands.UpdateOrderStatus;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.UnitTests;

public class ValidationTests
{
    [Fact]
    public async Task ValidationBehavior_short_circuits_and_returns_failed_result()
    {
        var behavior = new ValidationBehavior<CreateOrderCommand, Result<CreateOrderResponse>>(
            new[] { new CreateOrderCommandValidator() });
        var handlerCalled = false;

        var result = await behavior.Handle(
            new CreateOrderCommand(DeliveryAddress: "", Latitude: 200, Longitude: null, Notes: null),
            () =>
            {
                handlerCalled = true;
                return Task.FromResult(Result<CreateOrderResponse>.Success(new CreateOrderResponse(Guid.Empty, "x", 0)));
            },
            CancellationToken.None);

        Assert.False(handlerCalled);
        Assert.True(result.IsFailure);
        Assert.All(result.Errors, e => Assert.Equal(ErrorType.Validation, e.Type));
        Assert.Contains(result.Errors, e => e.Code == nameof(CreateOrderCommand.DeliveryAddress));
    }

    [Fact]
    public async Task ValidationBehavior_calls_handler_when_valid()
    {
        var behavior = new ValidationBehavior<CreateOrderCommand, Result<CreateOrderResponse>>(
            new[] { new CreateOrderCommandValidator() });

        var result = await behavior.Handle(
            new CreateOrderCommand("Tahrir Square 1, Cairo", 30.04, 31.23, null),
            () => Task.FromResult(Result<CreateOrderResponse>.Success(new CreateOrderResponse(Guid.Empty, "PZ", 10))),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(OrderStatus.OutForDelivery)] // driver-only transition
    [InlineData(OrderStatus.Delivered)]      // driver-only transition
    public void Admin_cannot_set_driver_statuses(OrderStatus status)
    {
        var result = new UpdateOrderStatusCommandValidator().Validate(new UpdateOrderStatusCommand(status, null) { OrderId = Guid.NewGuid() });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Reject_requires_reason()
    {
        var validator = new UpdateOrderStatusCommandValidator();

        Assert.False(validator.Validate(new UpdateOrderStatusCommand(OrderStatus.Cancelled, null) { OrderId = Guid.NewGuid() }).IsValid);
        Assert.True(validator.Validate(new UpdateOrderStatusCommand(OrderStatus.Cancelled, "Out of dough") { OrderId = Guid.NewGuid() }).IsValid);
    }

    [Theory]
    [InlineData(null, null, 1, PageRequest.DefaultPageSize)]
    [InlineData(0, 1000, 1, PageRequest.MaxPageSize)] // max page size enforced server-side
    [InlineData(3, 10, 3, 10)]
    public void PageRequest_is_normalised(int? page, int? size, int expectedPage, int expectedSize)
    {
        var request = new PageRequest(page, size);

        Assert.Equal(expectedPage, request.PageNumber);
        Assert.Equal(expectedSize, request.PageSize);
    }
}
