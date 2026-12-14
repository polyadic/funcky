#if STATIC_ABSTRACT_MEMBERS
namespace Funcky;

/// <remarks>Combining two sequences concatenates them. There is no empty <see cref="NonEmpty{T}"/>, so it is a semigroup and not a monoid.</remarks>
public sealed partial class NonEmpty<T> : ISemigroup<NonEmpty<T>>
{
    static NonEmpty<T> ISemigroup<NonEmpty<T>>.Combine(NonEmpty<T> left, NonEmpty<T> right) => left.Concat(right);
}
#endif
