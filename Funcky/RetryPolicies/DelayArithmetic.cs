namespace Funcky.RetryPolicies;

internal static class DelayArithmetic
{
    /// <summary>Multiplies a non-negative delay by a non-negative factor and returns <see cref="TimeSpan.MaxValue"/> instead of overflowing,
    /// so that a long exponential back-off can still be capped by <see cref="RetryPolicyExtensions.WithMaxDelay"/>.</summary>
    /// <remarks>A zero delay stays zero, also for an infinite factor: <c>0 × ∞</c> is <see cref="double.NaN"/>, which converts to
    /// <see cref="long.MinValue"/> on .NET Framework and on .NET before 9, a negative delay.</remarks>
    public static TimeSpan SaturatingMultiply(TimeSpan delay, double factor)
    {
        if (delay == TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        var ticks = Math.Round(delay.Ticks * factor);
        return ticks >= long.MaxValue
            ? TimeSpan.MaxValue
            : new TimeSpan((long)ticks);
    }
}
