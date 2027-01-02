namespace PizzaTracking.Application.Common.Models;

/// <summary>
/// Normalised paging input. The max page size is enforced SERVER-side so a client
/// can never ask for 1,000,000 rows.
/// </summary>
public readonly record struct PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
    public const int MaxPageNumber = 100_000;

    public PageRequest(int? pageNumber, int? pageSize)
    {
        PageNumber = Math.Clamp(pageNumber ?? 1, 1, MaxPageNumber); // avoids int overflow in Skip
        PageSize = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
    }

    public int PageNumber { get; }
    public int PageSize { get; }
    public int Skip => (PageNumber - 1) * PageSize;
}
