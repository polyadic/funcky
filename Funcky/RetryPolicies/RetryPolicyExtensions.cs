using Funcky.Internal.Validators;

namespace Funcky.RetryPolicies;

public static class RetryPolicyExtensions
{
    private const double DefaultJitterRatio = 0.2;

    extension(IRetryPolicy retryPolicy)
    {
        /// <summary>Limits every delay of the policy to <paramref name="maxDelay"/>; the number of retries stays the same.</summary>
        [Pure]
        public IRetryPolicy WithMaxDelay(TimeSpan maxDelay)
            => new MaxDelayRetryPolicy(
                retryPolicy ?? throw new ArgumentNullException(nameof(retryPolicy)),
                DelayValidator.Validate(maxDelay, nameof(maxDelay)));

        /// <summary>Spreads every delay of the policy randomly over ±20 % of it, so that clients that failed together do not retry in lockstep.</summary>
        /// <param name="random">The source of randomness. It is called once per retry; pass <c>Random.Shared</c> when the policy is used by several threads at once.</param>
        [Pure]
        public IRetryPolicy WithJitter(Random random)
            => retryPolicy.WithJitter(random, DefaultJitterRatio);

        /// <summary>Spreads every delay of the policy uniformly over <c>delay × [1 − ratio, 1 + ratio]</c>, so that clients that failed together do not retry in lockstep.</summary>
        /// <param name="random">The source of randomness. It is called once per retry; pass <c>Random.Shared</c> when the policy is used by several threads at once.</param>
        /// <param name="ratio">How far a delay may deviate from the delay of the policy, between 0 and 1.</param>
        [Pure]
        public IRetryPolicy WithJitter(Random random, double ratio)
            => new JitterRetryPolicy(
                retryPolicy ?? throw new ArgumentNullException(nameof(retryPolicy)),
                random ?? throw new ArgumentNullException(nameof(random)),
                ratio is >= 0 and <= 1 ? ratio : throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "The ratio must be between 0 and 1"));
    }

    private sealed class MaxDelayRetryPolicy(IRetryPolicy retryPolicy, TimeSpan maxDelay) : IRetryPolicy
    {
        public int MaxRetries => retryPolicy.MaxRetries;

        public TimeSpan Delay(int retryCount)
            => retryPolicy.Delay(retryCount) is var delay && delay > maxDelay
                ? maxDelay
                : delay;
    }

    private sealed class JitterRetryPolicy(IRetryPolicy retryPolicy, Random random, double ratio) : IRetryPolicy
    {
        public int MaxRetries => retryPolicy.MaxRetries;

        public TimeSpan Delay(int retryCount)
            => DelayArithmetic.SaturatingMultiply(retryPolicy.Delay(retryCount), 1 + (ratio * ((2 * random.NextDouble()) - 1)));
    }
}
