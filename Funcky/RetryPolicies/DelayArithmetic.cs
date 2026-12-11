namespace Funcky.RetryPolicies;

internal static class DelayArithmetic
{
    /// <summary>Multiplies a non-negative delay by a non-negative factor and returns <see cref="TimeSpan.MaxValue"/> instead of overflowing,
    /// so that a long exponential back-off can still be capped by <see cref="RetryPolicyExtensions.WithMaxDelay"/>.</summary>
    public static TimeSpan SaturatingMultiply(TimeSpan delay, double factor)
    {
        var ticks = Math.Round(delay.Ticks * factor);
        return ticks >= long.MaxValue
            ? TimeSpan.MaxValue
            : new TimeSpan((long)ticks);
    }
}
