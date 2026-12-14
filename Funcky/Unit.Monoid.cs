#if STATIC_ABSTRACT_MEMBERS
namespace Funcky;

/// <remarks>There is only one <see cref="Unit"/>, so combining two of them gives that one again.</remarks>
public readonly partial struct Unit : IMonoid<Unit>
{
    static Unit IMonoid<Unit>.Empty => Value;

    static Unit ISemigroup<Unit>.Combine(Unit left, Unit right) => Value;
}
#endif
