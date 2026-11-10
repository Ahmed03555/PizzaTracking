namespace PizzaTracking.Application.Common.Messaging;

/// <summary>
/// Implemented by commands that change cached data. After the command succeeds,
/// <c>CacheInvalidationBehavior</c> removes every entry carrying one of these tags
/// (in L1 memory AND Redis) - so we never serve stale menus.
/// </summary>
public interface IInvalidatesCache
{
    IReadOnlyCollection<string> CacheTags { get; }
}
