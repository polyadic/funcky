using Funcky.RetryPolicies;

namespace Funcky.Test.RetryPolicies;

public sealed class RetryPolicyExtensionsTest
{
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    [Fact]
    public void WithMaxDelayCapsTheDelaysAndKeepsTheNumberOfRetries()
    {
        var retryPolicy = new LinearBackOffRetryPolicy(maxRetries: 4, OneSecond).WithMaxDelay(TimeSpan.FromSeconds(3));

        Assert.Equal(4, retryPolicy.MaxRetries);
        Assert.Equal(
            [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3)],
            Enumerable.Range(1, retryPolicy.MaxRetries).Select(retryPolicy.Delay));
    }

    [Fact]
    public void WithMaxDelayCapsAnExponentialBackOffThatWouldOverflow()
    {
        var retryPolicy = new ExponentialBackOffRetryPolicy(maxRetries: 100, OneSecond, factor: 2).WithMaxDelay(TimeSpan.FromMinutes(1));

        Assert.Equal(TimeSpan.FromMinutes(1), retryPolicy.Delay(100));
    }

    [Fact]
    public void WithMaxDelayRejectsANegativeDelay()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new NoDelayRetryPolicy(3).WithMaxDelay(TimeSpan.FromSeconds(-1)));

        Assert.Equal("maxDelay", exception.ParamName);
    }

    [Theory]
    [InlineData(0.0, 800)]
    [InlineData(0.5, 1000)]
    [InlineData(1.0, 1200)]
    public void WithJitterSpreadsTheDelayOverTwentyPercentByDefault(double randomValue, int expectedMilliseconds)
    {
        var retryPolicy = new ConstantDelayPolicy(maxRetries: 3, OneSecond).WithJitter(new FixedRandom(randomValue));

        Assert.Equal(3, retryPolicy.MaxRetries);
        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), retryPolicy.Delay(1));
    }

    [Theory]
    [InlineData(0.0, 500)]
    [InlineData(0.75, 1250)]
    public void WithJitterSpreadsTheDelayOverTheGivenRatio(double randomValue, int expectedMilliseconds)
    {
        var retryPolicy = new ConstantDelayPolicy(maxRetries: 3, OneSecond).WithJitter(new FixedRandom(randomValue), ratio: 0.5);

        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), retryPolicy.Delay(1));
    }

    [Fact]
    public void WithJitterDrawsANewRandomValueForEveryDelay()
    {
        var retryPolicy = new ConstantDelayPolicy(maxRetries: 3, OneSecond).WithJitter(new Random(42));

        var delays = Enumerable.Range(1, retryPolicy.MaxRetries).Select(retryPolicy.Delay).ToList();

        Assert.All(delays, delay => Assert.InRange(delay, TimeSpan.FromMilliseconds(800), TimeSpan.FromMilliseconds(1200)));
        Assert.Equal(delays.Count, delays.Distinct().Count());
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    public void WithJitterRejectsARatioOutsideOfZeroToOne(double ratio)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new NoDelayRetryPolicy(3).WithJitter(new Random(42), ratio));

        Assert.Equal("ratio", exception.ParamName);
    }

    [Fact]
    public void JitterAppliedBeforeTheMaxDelayNeverExceedsIt()
    {
        var retryPolicy = new ConstantDelayPolicy(maxRetries: 3, OneSecond)
            .WithJitter(new FixedRandom(1.0))
            .WithMaxDelay(OneSecond);

        Assert.Equal(OneSecond, retryPolicy.Delay(1));
    }

    private sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
    }
}
