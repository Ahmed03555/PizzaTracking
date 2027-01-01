using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Domain.Errors;

public static class DeliveryErrors
{
    public static readonly Error NotFound = Error.NotFound("Delivery.NotFound", "Delivery not found.");
    public static readonly Error NoActiveDelivery = Error.Conflict("Delivery.NoActive", "You have no active delivery.");
    public static readonly Error LocationUnavailable = Error.NotFound("Delivery.LocationUnavailable", "Driver location is not available yet.");
    public static readonly Error AlreadyStarted = Error.Conflict("Delivery.AlreadyStarted", "The delivery has already started.");
    public static readonly Error StaleLocation = Error.Conflict("Delivery.StaleLocation", "Location point is older than the last accepted one.");

    public static Error InvalidState(DeliveryStatus from, DeliveryStatus to) =>
        Error.Conflict("Delivery.InvalidState", $"Cannot move delivery from {from} to {to}.");
}
