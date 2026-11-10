using PizzaTracking.Domain.Common;

namespace PizzaTracking.Domain.UnitTests;

public class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("X.NotFound", "missing");

    [Fact]
    public void Implicit_conversion_from_value_is_success()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Implicit_conversion_from_error_is_failure()
    {
        Result<int> result = SomeError;

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Success_without_value_is_cached()
    {
        Assert.Same(Result.Success(), Result.Success());
    }
}
