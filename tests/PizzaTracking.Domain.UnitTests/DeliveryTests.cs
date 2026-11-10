using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Domain.UnitTests;

public class DeliveryTests
{
    private static readonly DateTime Now = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Happy_path_assigned_accepted_in_transit_completed()
    {
        var delivery = Delivery.Assign(Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.True(delivery.Accept(Now).IsSuccess);
        Assert.True(delivery.Start(Now).IsSuccess);
        Assert.True(delivery.Complete(Now).IsSuccess);
        Assert.Equal(DeliveryStatus.Completed, delivery.Status);
    }

    [Fact]
    public void Cannot_start_before_accepting()
    {
        var delivery = Delivery.Assign(Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.True(delivery.Start(Now).IsFailure);
        Assert.Equal(DeliveryStatus.Assigned, delivery.Status);
    }

    [Fact]
    public void Out_of_order_location_is_ignored()
    {
        var delivery = Delivery.Assign(Guid.NewGuid(), Guid.NewGuid(), Now);
        delivery.SnapshotLocation(30.1, 31.1, Now);

        delivery.SnapshotLocation(10, 10, Now.AddSeconds(-5));

        Assert.Equal(30.1, delivery.LastLatitude);
        Assert.Equal(Now, delivery.LastLocationAt);
    }
}
