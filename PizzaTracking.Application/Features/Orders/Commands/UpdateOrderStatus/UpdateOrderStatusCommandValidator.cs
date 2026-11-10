using FluentValidation;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Application.Features.Orders.Commands.UpdateOrderStatus;

internal sealed class UpdateOrderStatusCommandValidator : AbstractValidator<UpdateOrderStatusCommand>
{
    // Driver-owned transitions (OutForDelivery / Delivered) are NOT allowed from the admin endpoint.
    private static readonly OrderStatus[] AdminStatuses =
        { OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.Cancelled };

    public UpdateOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Status)
            .IsInEnum()
            .Must(s => AdminStatuses.Contains(s))
            .WithMessage("Admin can only set Confirmed, Preparing, Ready or Cancelled.");

        RuleFor(x => x.Reason)
            .NotEmpty().When(x => x.Status == OrderStatus.Cancelled)
            .WithMessage("A reason is required when rejecting an order.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
