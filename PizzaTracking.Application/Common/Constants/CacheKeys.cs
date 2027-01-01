namespace PizzaTracking.Application.Common.Constants;

/// <summary>
/// Every cache key/tag in ONE place → no typos, easy invalidation.
/// Tags let us drop a whole family of entries (e.g. every pizza page) with one call.
/// </summary>
public static class CacheKeys
{
    public static class Tags
    {
        public const string Pizzas = "pizzas";
        public const string Categories = "categories";

        public static string Driver(Guid driverId) => $"driver:{driverId}";
    }

    public const string CategoryList = "categories:list";

    public static string PizzaById(Guid id) => $"pizzas:id:{id}";

    public static string PizzaPage(string? search, Guid? categoryId, bool onlyAvailable, int page, int size) =>
        $"pizzas:page:{Normalize(search)}:{categoryId}:{onlyAvailable}:{page}:{size}";

    public static string PizzaSuggestions(string term, int limit) => $"pizzas:suggest:{Normalize(term)}:{limit}";

    /// <summary>Driver → active delivery mapping, hit on every GPS ping (every 5 s).</summary>
    public static string ActiveDelivery(Guid driverId) => $"driver:{driverId}:active-delivery";

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "none" : "q=" + value.Trim().ToLowerInvariant();
}
