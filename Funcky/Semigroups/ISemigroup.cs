#if STATIC_ABSTRACT_MEMBERS
namespace Funcky;

/// <summary>A type whose values can be combined into one value of the same type.</summary>
/// <remarks>
/// <para><see cref="Combine"/> must be associative: <c>Combine(Combine(a, b), c)</c> equals <c>Combine(a, Combine(b, c))</c>,
/// so that a sequence can be combined in any grouping. It does not have to be commutative: concatenating lists is a semigroup.</para>
/// <para>Call it as <c>left.Combine(right)</c> through <see cref="SemigroupExtensions"/>, and combine a whole
/// <see cref="NonEmpty{T}"/> with <c>Fold()</c>. A type that also has an empty value is an <see cref="IMonoid{TSelf}"/>.</para>
/// </remarks>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface ISemigroup<TSelf>
    where TSelf : ISemigroup<TSelf>
{
    /// <summary>Combines two values into one. Must be associative.</summary>
    [Pure]
    static abstract TSelf Combine(TSelf left, TSelf right);
}
#endif
