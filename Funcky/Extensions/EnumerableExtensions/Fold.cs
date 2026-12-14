#if STATIC_ABSTRACT_MEMBERS
using Funcky.Internal.Validators;

namespace Funcky.Extensions;

public static partial class EnumerableExtensions
{
    /// <param name="source">The values to combine.</param>
    /// <typeparam name="TSource">A monoid: a type that can be combined and has an empty value.</typeparam>
    extension<TSource>(IEnumerable<TSource> source)
        where TSource : IMonoid<TSource>
    {
        /// <summary>Combines all values from left to right, starting with <see cref="IMonoid{TSelf}.Empty"/>. An empty sequence returns <see cref="IMonoid{TSelf}.Empty"/>.</summary>
        [Pure]
        public TSource Fold()
        {
            ArgumentValidator.NotNull(source);

            var accumulator = TSource.Empty;

            foreach (var item in source)
            {
                accumulator = TSource.Combine(accumulator, item);
            }

            return accumulator;
        }
    }

    /// <param name="source">The values to combine.</param>
    /// <typeparam name="TSource">A semigroup: a type that can be combined.</typeparam>
    extension<TSource>(NonEmpty<TSource> source)
        where TSource : notnull, ISemigroup<TSource>
    {
        /// <summary>Combines all values from left to right. It needs no empty value, because the sequence is never empty.</summary>
        [Pure]
        public TSource Fold()
            => ArgumentValidator.NotNull(source).Aggregate(TSource.Combine);
    }

    /// <param name="source">The optional values to combine.</param>
    /// <typeparam name="TItem">A semigroup: a type that can be combined.</typeparam>
    extension<TItem>(IEnumerable<Option<TItem>> source)
        where TItem : notnull, ISemigroup<TItem>
    {
        /// <summary>Combines all values that are present from left to right, and skips the empty ones. Returns None if no value is present.</summary>
        [Pure]
        public Option<TItem> Fold()
            => ArgumentValidator.NotNull(source).WhereSelect().ToNonEmptyOrNone().Select(static values => values.Fold());
    }
}
#endif
