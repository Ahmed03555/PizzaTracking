using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Domain.Entities;

/// <summary>Assignment of one driver to one order + its small state machine.</summary>
public class Delivery : BaseEntity
{
    public static readonly DeliveryStatus[] ActiveStatuses =
        { DeliveryStatus.Assigned, DeliveryStatus.Accepted, DeliveryStatus.InTransit };

    public Guid OrderId { get; set; }
    public Guid DriverId { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Assigned;
    public DateTime AssignedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public DateTime? LastLocationAt { get; set; }

    /// <summary>Used for optimistic concurrency control to detect conflicting updates.</summary>
    public byte[] RowVersion { get; set; } = default!;

    public Order Order { get; set; } = default!;
    public Driver Driver { get; set; } = default!;

    public static Delivery Assign(Guid orderId, Guid driverId, DateTime nowUtc) => new()
    {
        OrderId = orderId,
        DriverId = driverId,
        Status = DeliveryStatus.Assigned,
        AssignedAt = nowUtc
    };

    public Result Accept(DateTime nowUtc)
    {
        if (Status != DeliveryStatus.Assigned)
            return DeliveryErrors.InvalidState(Status, DeliveryStatus.Accepted);

        Status = DeliveryStatus.Accepted;
        AcceptedAt = nowUtc;
        return Result.Success();
    }

    public Result Start(DateTime nowUtc)
    {
        if (Status != DeliveryStatus.Accepted)
            return DeliveryErrors.InvalidState(Status, DeliveryStatus.InTransit);

        Status = DeliveryStatus.InTransit;
        StartedAt = nowUtc;
        return Result.Success();
    }

    public Result Complete(DateTime nowUtc)
    {
        if (Status != DeliveryStatus.InTransit)
            return DeliveryErrors.InvalidState(Status, DeliveryStatus.Completed);

        Status = DeliveryStatus.Completed;
        CompletedAt = nowUtc;
        return Result.Success();
    }

    /// <summary>Persists a throttled copy of the latest GPS point (Redis holds the live one).</summary>
    public void SnapshotLocation(double latitude, double longitude, DateTime recordedAtUtc)
    {
        if (LastLocationAt is not null && recordedAtUtc <= LastLocationAt)
            return; // out-of-order point → ignore

        LastLatitude = latitude;
        LastLongitude = longitude;
        LastLocationAt = recordedAtUtc;
    }
}
