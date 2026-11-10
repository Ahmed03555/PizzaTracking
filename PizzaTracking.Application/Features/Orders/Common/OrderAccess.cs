using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Application.Features.Orders.Common;

/// <summary>
/// Resource-based authorization for orders, shared by the REST queries and the SignalR hub
/// so the rule exists in exactly one place (docs §13.8).
/// </summary>
internal static class OrderAccess
{
    public static bool CanView(ICurrentUser user, Guid customerId, Guid? assignedDriverId)
    {
        if (user.IsInRole(Roles.Admin))
            return true;

        if (user.IsInRole(Roles.Driver))
            return assignedDriverId is not null && assignedDriverId == user.DriverId;

        return user.UserId == customerId;
    }
}
