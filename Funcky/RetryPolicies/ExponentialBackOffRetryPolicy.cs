using Funcky.Internal.Validators;

namespace Funcky.RetryPolicies;

/// <summary>Waits <c>firstDelay × factorⁿ⁻¹</c> before retry <c>n</c>, so the first retry waits <c>firstDelay</c>.</summary>
/// <param name="maxRetries">The maximum number of retries after the initial attempt.</param>
/// <param name="firstDelay">The delay before the first retry.</param>
/// <param name="factor">The factor by which the delay grows from one retry to the next. Must be at least 1.</param>
public sealed class ExponentialBackOffRetryPolicy(int maxRetries, TimeSpan firstDelay, double factor) : IRetryPolicy
{
    private const double DefaultFactor = 1.5;

    private readonly TimeSpan _firstDelay = DelayValidator.Validate(firstDelay, nameof(firstDelay));

    private readonly double _factor = BackOffFactorValidator.Validate(factor);

    /// <summary>Waits <c>firstDelay × 1.5ⁿ⁻¹</c> before retry <c>n</c>.</summary>
    /// <param name="maxRetries">The maximum number of retries after the initial attempt.</param>
    /// <param name="firstDelay">The delay before the first retry.</param>
    public ExponentialBackOffRetryPolicy(int maxRetries, TimeSpan firstDelay)
        : this(maxRetries, firstDelay, DefaultFactor)
    {
    }

    public int MaxRetries { get; } = MaxRetriesValidator.Validate(maxRetries);

    public TimeSpan Delay(int retryCount)
        => DelayArithmetic.SaturatingMultiply(_firstDelay, Math.Pow(_factor, retryCount - 1));
}
