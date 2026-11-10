using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Drivers.Queries.GetDrivers;

/// <summary>Drivers + availability for the "assign driver" dialog.</summary>
public sealed record GetDriversQuery(bool OnlyAvailable = false) : IQuery<IReadOnlyList<DriverDto>>;

public sealed record DriverDto(
    Guid Id,
    Guid UserId,
    string? Name,
    string? VehicleInfo,
    bool IsAvailable,
    bool IsActive,
    bool HasActiveDelivery);
