using PizzaTracking.Domain.Enums;

namespace PizzaTracking.Domain.Insights;

/// <summary>Average minutes per stage.</summary>
public sealed record StageDurations(double Accept, double Kitchen, double Pickup, double Drive)
{
    public static readonly StageDurations Default = new(3, 18, 5, 20);
}

public static class EtaCalculator
{
    private const double CitySpeedKmH = 25;
    private const double DetourFactor = 1.3; // roads are longer than a straight line

    /// <returns>Whole minutes (at least 1), or null when the order is finished.</returns>
    public static int? RemainingMinutes(
        OrderStatus status, StageDurations avg, DateTime stageStartedUtc, DateTime nowUtc, double? liveDistanceKm = null)
    {
        var elapsed = Math.Max(0, (nowUtc - stageStartedUtc).TotalMinutes);
        double Left(double stage) => Math.Max(1, stage - elapsed);

        double? minutes = status switch
        {
            OrderStatus.Pending => Left(avg.Accept) + avg.Kitchen + avg.Pickup + avg.Drive,
            OrderStatus.Confirmed or OrderStatus.Preparing => Left(avg.Kitchen) + avg.Pickup + avg.Drive,
            OrderStatus.Ready => Left(avg.Pickup) + avg.Drive,
            OrderStatus.OutForDelivery => liveDistanceKm is { } km
                ? Math.Max(1, km * DetourFactor / CitySpeedKmH * 60)
                : Left(avg.Drive),
            _ => null
        };
        return minutes is null ? null : (int)Math.Ceiling(minutes.Value);
    }

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        static double Rad(double d) => d * Math.PI / 180;
        var a = Math.Pow(Math.Sin(Rad(lat2 - lat1) / 2), 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(Rad(lon2 - lon1) / 2), 2);
        return 6371 * 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}
