using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Models;
using Xunit;

public class EdgeCaseTests
{
    [Fact]
    public void Huge_page_number_does_not_overflow_skip() =>
        Assert.True(new PageRequest(int.MaxValue, 50).Skip > 0);

    [Fact]
    public void Searching_for_underscore_does_not_share_the_unfiltered_cache_entry() =>
        Assert.NotEqual(CacheKeys.PizzaPage(null, null, true, 1, 20), CacheKeys.PizzaPage("_", null, true, 1, 20));
}
