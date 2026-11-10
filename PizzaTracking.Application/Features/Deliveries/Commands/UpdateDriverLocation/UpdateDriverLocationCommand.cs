using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Deliveries.Commands.UpdateDriverLocation;

/// <summary>
/// GPS ping sent every ~5 s by the driver app. The driver id comes from the JWT and the
/// order is resolved server-side, so the body only carries the coordinates.
/// </summary>
public sealed record UpdateDriverLocationCommand(double Latitude, double Longitude, DateTime RecordedAt) : ICommand;
