using Funcky.RetryPolicies;

namespace Funcky.Test.RetryPolicies;

public sealed class ExponentialBackOffRetryPolicyTest
{
    [Fact]
    public void TheDelayBeforeTheFirstRetryIsTheFirstDelay()
    {
        var firstDelay = TimeSpan.FromMilliseconds(100);
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 3, firstDelay);

        Assert.Equal(firstDelay, retryPolicy.Delay(1));
    }

    [Fact]
    public void TheDelayGrowsExponentiallyWithTheRetryCount()
    {
        var firstDelay = TimeSpan.FromMilliseconds(100);
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 3, firstDelay);

        Assert.Equal(
            [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(150), TimeSpan.FromMilliseconds(225)],
            Enumerable.Range(1, retryPolicy.MaxRetries).Select(retryPolicy.Delay));
    }

    [Fact]
    public void TheDelayGrowsByTheGivenFactor()
    {
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 4, TimeSpan.FromMilliseconds(100), factor: 2);

        Assert.Equal(
            [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400), TimeSpan.FromMilliseconds(800)],
            Enumerable.Range(1, retryPolicy.MaxRetries).Select(retryPolicy.Delay));
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(-2)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AFactorBelowOneOrNotFiniteIsRejected(double factor)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new ExponentialBackOffRetryPolicy(maxRetries: 3, TimeSpan.FromMilliseconds(100), factor));

        Assert.Equal("factor", exception.ParamName);
    }

    [Fact]
    public void ADelayThatWouldOverflowIsTheLargestTimeSpan()
    {
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 100, TimeSpan.FromSeconds(1), factor: 2);

        Assert.Equal(TimeSpan.MaxValue, retryPolicy.Delay(100));
    }

    [Fact]
    public void AZeroFirstDelayStaysZeroEvenWhenTheFactorOverflows()
    {
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 3, TimeSpan.Zero, factor: 1e308);

        Assert.Equal(TimeSpan.Zero, retryPolicy.Delay(3));
    }

    [Fact]
    public void ZeroRetriesAreAllowed()
    {
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 0, TimeSpan.FromMilliseconds(100));

        Assert.Equal(0, retryPolicy.MaxRetries);
    }

    [Fact]
    public void ANegativeNumberOfRetriesIsRejected()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new ExponentialBackOffRetryPolicy(maxRetries: -1, TimeSpan.FromMilliseconds(100)));

        Assert.Equal("maxRetries", exception.ParamName);
    }

    [Fact]
    public void ANegativeDelayIsRejected()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new ExponentialBackOffRetryPolicy(maxRetries: 3, TimeSpan.FromMilliseconds(-1)));

        Assert.Equal("firstDelay", exception.ParamName);
    }
}
