#if ASYNC_SUPPORTED
using Funcky.Internal.Validators;

namespace Funcky.Extensions;

public static partial class AsyncEnumerableExtensions
{
    /// <param name="source">The sequence to copy.</param>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    extension<TSource>(IAsyncEnumerable<TSource> source)
        where TSource : notnull
    {
        /// <summary>
        /// Copies the sequence into a <see cref="NonEmpty{T}"/>, or returns None if the sequence is empty.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        [Pure]
        public ValueTask<Option<NonEmpty<TSource>>> ToNonEmptyOrNoneAsync(CancellationToken cancellationToken = default)
            => ToNonEmptyOrNoneInternal(ArgumentValidator.NotNull(source), cancellationToken);
    }

    private static async ValueTask<Option<NonEmpty<TSource>>> ToNonEmptyOrNoneInternal<TSource>(IAsyncEnumerable<TSource> source, CancellationToken cancellationToken)
        where TSource : notnull
    {
#pragma warning disable CA2007
        await using var enumerator = source.ConfigureAwait(false).WithCancellation(cancellationToken).GetAsyncEnumerator();
#pragma warning restore CA2007

        if (!await enumerator.MoveNextAsync())
        {
            return Option<NonEmpty<TSource>>.None;
        }

        var head = enumerator.Current;
        var tail = new List<TSource>();

        while (await enumerator.MoveNextAsync())
        {
            tail.Add(enumerator.Current);
        }

        return NonEmpty.Create(head, tail);
    }
}
#endif
