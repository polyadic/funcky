using System.Collections.Immutable;
using Funcky.Internal.Validators;

namespace Funcky;

public sealed partial class NonEmpty<T>
{
    /// <summary>Returns the first element. Unlike <see cref="Enumerable.First{TSource}(IEnumerable{TSource})"/> it cannot throw.</summary>
    [Pure]
    public T First() => _head;

    /// <summary>Returns the last element. Unlike <see cref="Enumerable.Last{TSource}(IEnumerable{TSource})"/> it cannot throw.</summary>
    [Pure]
    public T Last() => _tail.IsEmpty ? _head : _tail[_tail.Length - 1];

    /// <summary>Returns the smallest element compared by <see cref="Comparer{T}.Default"/>; the first one if several are equally small.</summary>
    [Pure]
    public T Min() => MinBy(Identity);

    /// <summary>Returns the largest element compared by <see cref="Comparer{T}.Default"/>; the first one if several are equally large.</summary>
    [Pure]
    public T Max() => MaxBy(Identity);

    /// <summary>Returns the element with the smallest key compared by <see cref="Comparer{T}.Default"/>; the first one if several keys are equally small.</summary>
    [Pure]
    public T MinBy<TKey>(Func<T, TKey> keySelector)
        => ExtremumBy(ArgumentValidator.NotNull(keySelector), static comparison => comparison < 0);

    /// <summary>Returns the element with the largest key compared by <see cref="Comparer{T}.Default"/>; the first one if several keys are equally large.</summary>
    [Pure]
    public T MaxBy<TKey>(Func<T, TKey> keySelector)
        => ExtremumBy(ArgumentValidator.NotNull(keySelector), static comparison => comparison > 0);

    /// <summary>Applies an accumulator function over the sequence, using the first element as the seed.
    /// Unlike <see cref="Enumerable.Aggregate{TSource}(IEnumerable{TSource}, Func{TSource, TSource, TSource})"/> it cannot throw for an empty sequence.</summary>
    /// <remarks>The accumulator function is never invoked for a sequence with a single element.</remarks>
    [Pure]
    public T Aggregate(Func<T, T, T> func)
    {
        ArgumentValidator.NotNull(func);

        var accumulator = _head;

        foreach (var item in _tail)
        {
            accumulator = func(accumulator, item);
        }

        return accumulator;
    }

    /// <summary>Projects each element into a new form. The result has as many elements, so it is not empty either.</summary>
    [Pure]
    public NonEmpty<TResult> Select<TResult>(Func<T, TResult> selector)
        where TResult : notnull
    {
        ArgumentValidator.NotNull(selector);

        var head = selector(_head);
        var tail = ImmutableArray.CreateBuilder<TResult>(_tail.Length);

        foreach (var item in _tail)
        {
            tail.Add(selector(item));
        }

        return new(head, tail.MoveToImmutable());
    }

    /// <summary>Projects each element to a non-empty sequence and flattens the results into one, which is not empty either.</summary>
    [Pure]
    public NonEmpty<TResult> SelectMany<TResult>(Func<T, NonEmpty<TResult>> selector)
        where TResult : notnull
        => SelectMany(selector, static (_, result) => result);

    /// <summary>Projects each element to a non-empty sequence, flattens the results into one and invokes a result selector on each of its elements. The result is not empty either.</summary>
    /// <remarks>This overload makes <see cref="NonEmpty{T}"/> usable with several <c>from</c> clauses in query syntax.</remarks>
    [Pure]
    public NonEmpty<TResult> SelectMany<TCollection, TResult>(Func<T, NonEmpty<TCollection>> collectionSelector, Func<T, TCollection, TResult> resultSelector)
        where TCollection : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(collectionSelector);
        ArgumentValidator.NotNull(resultSelector);

        var firstCollection = collectionSelector(_head);
        var head = resultSelector(_head, firstCollection._head);
        var tail = ImmutableArray.CreateBuilder<TResult>();
        AddResults(tail, _head, firstCollection._tail, resultSelector);

        foreach (var item in _tail)
        {
            AddResults(tail, item, collectionSelector(item), resultSelector);
        }

        return new(head, tail.ToImmutable());
    }

    /// <summary>Returns a sequence with <paramref name="element"/> added at the end.</summary>
    [Pure]
    public NonEmpty<T> Append(T element) => new(_head, _tail.Add(element));

    /// <summary>Returns a sequence with <paramref name="element"/> added at the start.</summary>
    [Pure]
    public NonEmpty<T> Prepend(T element) => new(element, _tail.Insert(0, _head));

    /// <summary>Returns a sequence with the elements of <paramref name="second"/> added at the end. It is not empty, even if <paramref name="second"/> is.</summary>
    [Pure]
    public NonEmpty<T> Concat(IEnumerable<T> second) => new(_head, _tail.AddRange(ArgumentValidator.NotNull(second)));

    private static void AddResults<TCollection, TResult>(ImmutableArray<TResult>.Builder results, T item, IEnumerable<TCollection> collection, Func<T, TCollection, TResult> resultSelector)
    {
        foreach (var element in collection)
        {
            results.Add(resultSelector(item, element));
        }
    }

    private T ExtremumBy<TKey>(Func<T, TKey> keySelector, Func<int, bool> isBetter)
    {
        var comparer = Comparer<TKey>.Default;
        var extremum = _head;
        var extremumKey = keySelector(_head);

        foreach (var item in _tail)
        {
            var key = keySelector(item);

            if (isBetter(comparer.Compare(key, extremumKey)))
            {
                extremum = item;
                extremumKey = key;
            }
        }

        return extremum;
    }
}
