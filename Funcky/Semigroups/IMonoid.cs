#if STATIC_ABSTRACT_MEMBERS
namespace Funcky;

/// <summary>A semigroup with an empty value: combining a value with <see cref="Empty"/> returns the value unchanged.</summary>
/// <remarks>
/// <para><c>Combine(Empty, a)</c> and <c>Combine(a, Empty)</c> must both equal <c>a</c>. Because of the empty value, any sequence
/// can be combined with <c>Fold()</c>, also an empty one.</para>
/// </remarks>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IMonoid<TSelf> : ISemigroup<TSelf>
    where TSelf : IMonoid<TSelf>
{
    /// <summary>The value that changes nothing when combined with another value.</summary>
    [Pure]
    static abstract TSelf Empty { get; }
}
#endif
