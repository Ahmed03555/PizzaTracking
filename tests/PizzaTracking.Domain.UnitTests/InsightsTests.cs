using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Insights;
using Xunit;

public class InsightsTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(OrderStatus.Pending, 0, 46)]
    [InlineData(OrderStatus.Preparing, 8, 35)]
    [InlineData(OrderStatus.Preparing, 60, 26)] // overdue stage never goes negative
    [InlineData(OrderStatus.OutForDelivery, 5, 15)]
    public void Eta_counts_remaining_stages(OrderStatus status, int elapsed, int expected) =>
        Assert.Equal(expected, EtaCalculator.RemainingMinutes(status, StageDurations.Default, Now.AddMinutes(-elapsed), Now));

    [Fact]
    public void Finished_orders_have_no_eta() =>
        Assert.Null(EtaCalculator.RemainingMinutes(OrderStatus.Delivered, StageDurations.Default, Now, Now));

    [Fact]
    public void Live_distance_overrides_the_average() =>
        Assert.Equal(16, EtaCalculator.RemainingMinutes(OrderStatus.OutForDelivery, StageDurations.Default, Now, Now, 5));

    [Fact]
    public void Distance_of_one_degree_latitude_is_about_111_km() =>
        Assert.InRange(EtaCalculator.DistanceKm(30, 31, 31, 31), 110, 112);

    [Fact]
    public void Forecast_averages_the_same_weekday_including_quiet_weeks()
    {
        var target = new DateOnly(2027, 1, 15);
        var history = new[] { new DateTime(2027, 1, 1, 20, 0, 0), new DateTime(2027, 1, 1, 20, 30, 0) };
        Assert.Equal(1.0, DemandForecaster.ByHour(history, target)[20]); // 2 orders over 2 Fridays
        Assert.All(DemandForecaster.ByHour(Array.Empty<DateTime>(), target), v => Assert.Equal(0, v));
    }

    [Fact]
    public void Every_day_of_the_year_has_a_start_in_Cairo_despite_DST()
    {
        var clock = new RestaurantClock(TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"));
        for (var d = new DateOnly(2026, 1, 1); d.Year == 2026; d = d.AddDays(1))
            Assert.Equal(d, DateOnly.FromDateTime(clock.ToLocal(clock.StartOfDayUtc(d))));
    }
}
