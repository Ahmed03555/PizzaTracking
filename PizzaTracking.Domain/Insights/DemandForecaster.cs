namespace PizzaTracking.Domain.Insights;

public static class DemandForecaster
{
    /// <summary>Expected orders per hour: mean of the same weekday, counting quiet weeks as zero.</summary>
    public static double[] ByHour(IReadOnlyCollection<DateTime> localOrderTimes, DateOnly target)
    {
        var result = new double[24];
        if (localOrderTimes.Count == 0) return result;

        var first = DateOnly.FromDateTime(localOrderTimes.Min());
        var days = 0;
        for (var d = target.AddDays(-7); d >= first; d = d.AddDays(-7)) days++;
        if (days == 0) return result;

        foreach (var t in localOrderTimes)
        {
            var day = DateOnly.FromDateTime(t);
            if (day < target && day.DayOfWeek == target.DayOfWeek) result[t.Hour]++;
        }
        for (var h = 0; h < 24; h++) result[h] = Math.Round(result[h] / days, 1);
        return result;
    }
}
