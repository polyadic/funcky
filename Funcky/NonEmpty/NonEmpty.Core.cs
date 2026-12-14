using System.Collections;
using System.Collections.Immutable;

namespace Funcky;

/// <summary>An immutable sequence with at least one element: a <see cref="Head"/> followed by a possibly empty <see cref="Tail"/>.</summary>
/// <remarks>
/// <para>Because the sequence is never empty, operations that throw or return an <see cref="Option{TItem}"/> on an ordinary
/// sequence are total here: <see cref="First"/>, <see cref="Last"/>, <see cref="Min()"/>, <see cref="Max()"/> and
/// <see cref="Aggregate"/> without a seed. <see cref="Select{TResult}"/>, <see cref="SelectMany{TResult}"/>,
/// <see cref="Append"/>, <see cref="Prepend"/> and <see cref="Concat"/> keep the guarantee and return a <see cref="NonEmpty{T}"/>.
/// Everything else, <c>Where</c> for example, is the LINQ operator on <see cref="IEnumerable{T}"/>.</para>
/// <para><see cref="NonEmpty{T}"/> is a class and not a struct, because <c>default</c> of a struct would be an empty sequence.
/// It has no collection expression builder either: <c>[]</c> is a valid collection expression, so the builder could only fail
/// at runtime. Create it with <see cref="NonEmpty.Create{T}(T, T[])"/> or <see cref="Extensions.EnumerableExtensions.ToNonEmptyOrNone{TSource}"/>.</para>
/// <para>Two instances are equal when they have equal elements in the same order.</para>
/// </remarks>
/// <typeparam name="T">The type of the elements.</typeparam>
#if JSON_CONVERTER_OPEN_GENERIC
[System.Text.Json.Serialization.JsonConverter(typeof(NonEmptyJsonConverter<>))]
#endif
public sealed partial class NonEmpty<T> : IReadOnlyList<T>, IEquatable<NonEmpty<T>>
    where T : notnull
{
    private readonly T _head;
    private readonly ImmutableArray<T> _tail;

    internal NonEmpty(T head, ImmutableArray<T> tail)
    {
        _head = head;
        _tail = tail;
    }

    /// <summary>The first element.</summary>
    public T Head => _head;

    /// <summary>All elements after the first, possibly none.</summary>
    public IReadOnlyList<T> Tail => _tail;

    /// <summary>The number of elements, at least 1.</summary>
    public int Count => _tail.Length + 1;

    public T this[int index]
        => index == 0
            ? _head
            : index > 0 && index <= _tail.Length
                ? _tail[index - 1]
                : throw new ArgumentOutOfRangeException(nameof(index), index, "The index must be between 0 and Count - 1");

    [Pure]
    public static bool operator ==(NonEmpty<T>? left, NonEmpty<T>? right)
        => left is null
            ? right is null
            : left.Equals(right);

    [Pure]
    public static bool operator !=(NonEmpty<T>? left, NonEmpty<T>? right)
        => !(left == right);

    public IEnumerator<T> GetEnumerator()
    {
        yield return _head;

        foreach (var item in _tail)
        {
            yield return item;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
        => GetEnumerator();

    [Pure]
    public bool Equals(NonEmpty<T>? other)
        => other is not null
            && (ReferenceEquals(this, other)
                || (EqualityComparer<T>.Default.Equals(_head, other._head) && _tail.SequenceEqual(other._tail)));

    [Pure]
    public override bool Equals(object? obj)
        => obj is NonEmpty<T> other && Equals(other);

    [Pure]
    public override int GetHashCode()
    {
        var hashCode = default(HashCode);
        hashCode.Add(_head);

        foreach (var item in _tail)
        {
            hashCode.Add(item);
        }

        return hashCode.ToHashCode();
    }
}
