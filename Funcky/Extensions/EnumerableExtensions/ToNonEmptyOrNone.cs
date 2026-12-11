using System.Collections.Immutable;
using Funcky.Internal.Validators;

namespace Funcky.Extensions;

public static partial class EnumerableExtensions
{
    /// <param name="source">The sequence to copy.</param>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    extension<TSource>(IEnumerable<TSource> source)
        where TSource : notnull
    {
        /// <summary>
        /// Copies the sequence into a <see cref="NonEmpty{T}"/>, or returns None if the sequence is empty.
        /// </summary>
        /// <remarks>The sequence is enumerated once. A <see cref="NonEmpty{T}"/> is returned as it is, because it is immutable.</remarks>
        [Pure]
        public Option<NonEmpty<TSource>> ToNonEmptyOrNone()
        {
            ArgumentValidator.NotNull(source);

            if (source is NonEmpty<TSource> nonEmpty)
            {
                return nonEmpty;
            }

            using var enumerator = source.GetEnumerator();

            if (!enumerator.MoveNext())
            {
                return Option<NonEmpty<TSource>>.None;
            }

            var head = enumerator.Current;
            var tail = ImmutableArray.CreateBuilder<TSource>();

            while (enumerator.MoveNext())
            {
                tail.Add(enumerator.Current);
            }

            return new NonEmpty<TSource>(head, tail.ToImmutable());
        }
    }
}
