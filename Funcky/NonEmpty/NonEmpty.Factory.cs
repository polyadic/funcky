using System.Collections.Immutable;
using Funcky.Internal.Validators;

namespace Funcky;

/// <summary>Creates <see cref="NonEmpty{T}"/> sequences.</summary>
public static class NonEmpty
{
    /// <summary>Creates a sequence from its first element and any number of further elements.</summary>
    [Pure]
    public static NonEmpty<T> Create<T>(T head, params T[] tail)
        where T : notnull
        => new(head, ImmutableArray.Create(ArgumentValidator.NotNull(tail)));

    /// <summary>Creates a sequence from its first element and a sequence of further elements, which is copied.</summary>
    [Pure]
    public static NonEmpty<T> Create<T>(T head, IEnumerable<T> tail)
        where T : notnull
        => new(head, ArgumentValidator.NotNull(tail).ToImmutableArray());
}
