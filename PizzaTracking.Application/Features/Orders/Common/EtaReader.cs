using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Orders.Common;

public sealed record EtaDto(OrderStatus Status, int? RemainingMinutes, DateTime? EstimatedAt, DriverLocationDto? DriverLocation);

internal sealed record EtaOrder(
    Guid Id, Guid CustomerId, Guid? DriverId, OrderStatus Status,
    DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? ReadyAt, DateTime? OutForDeliveryAt,
    double? Latitude, double? Longitude);

internal static class EtaReader
{
    public static Task<EtaOrder?> LoadAsync(IApplicationDbContext db, Guid orderId, CancellationToken ct) =>
        db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new EtaOrder(
                o.Id, o.CustomerId, o.Delivery != null ? o.Delivery.DriverId : (Guid?)null, o.Status,
                o.CreatedAt, o.ConfirmedAt, o.ReadyAt, o.OutForDeliveryAt,
                o.DeliveryLatitude, o.DeliveryLongitude))
            .FirstOrDefaultAsync(ct);

    public static async Task<EtaDto> BuildAsync(
        EtaOrder order, IApplicationDbContext db, ICacheService cache,
        IDriverLocationStore locations, DateTime now, CancellationToken ct)
    {
        var averages = await cache.GetOrCreateAsync("eta:averages", t => AveragesAsync(db, now, t),
            TimeSpan.FromMinutes(5), cancellationToken: ct);

        DriverLocationDto? location = null;
        double? km = null;
        if (order.Status == OrderStatus.OutForDelivery &&
            await locations.GetAsync(order.Id, ct) is { } live)
        {
            location = new DriverLocationDto(live.Latitude, live.Longitude, live.RecordedAt);
            if (order is { Latitude: { } lat, Longitude: { } lng })
                km = EtaCalculator.DistanceKm(live.Latitude, live.Longitude, lat, lng);
        }

        var stageStart = order.Status switch
        {
            OrderStatus.Confirmed or OrderStatus.Preparing => order.ConfirmedAt,
            OrderStatus.Ready => order.ReadyAt,
            OrderStatus.OutForDelivery => order.OutForDeliveryAt,
            _ => null
        } ?? order.CreatedAt;

        var minutes = EtaCalculator.RemainingMinutes(order.Status, averages, stageStart, now, km);
        return new EtaDto(order.Status, minutes, minutes is { } m ? now.AddMinutes(m) : null, location);
    }

    private static async Task<StageDurations> AveragesAsync(IApplicationDbContext db, DateTime now, CancellationToken ct)
    {
        var since = now.AddDays(-30);
        var rows = await db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Delivered && o.CreatedAt >= since)
            .OrderByDescending(o => o.CreatedAt)
            .Take(50)
            .Select(o => new { o.CreatedAt, o.ConfirmedAt, o.ReadyAt, o.OutForDeliveryAt, o.DeliveredAt })
            .ToListAsync(ct);

        static double Avg(IEnumerable<TimeSpan?> spans, double fallback)
        {
            var values = spans.Where(s => s.HasValue).Select(s => s!.Value.TotalMinutes).ToList();
            return values.Count < 5 ? fallback : values.Average(); // too little data -> default
        }

        var d = StageDurations.Default;
        return new StageDurations(
            Avg(rows.Select(r => r.ConfirmedAt - r.CreatedAt), d.Accept),
            Avg(rows.Select(r => r.ReadyAt - r.ConfirmedAt), d.Kitchen),
            Avg(rows.Select(r => r.OutForDeliveryAt - r.ReadyAt), d.Pickup),
            Avg(rows.Select(r => r.DeliveredAt - r.OutForDeliveryAt), d.Drive));
    }
}
