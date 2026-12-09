namespace Funcky.Monads;

/// <remarks>
/// Either values constructed using <c>default</c> are in an invalid state.
/// Any attempt to perform actions on such a value will throw a <see cref="NotSupportedException"/>.
/// </remarks>
public readonly partial struct Either<TLeft, TRight>
{
    // The monad operations branch on the state instead of going through Match: a lambda around the selector would
    // capture it and allocate a closure and a delegate on every call. TryGetValue throws for a default value, like Match.
    [Pure]
    public Either<TLeft, TResult> Select<TResult>(Func<TRight, TResult> selector)
        where TResult : notnull
        => TryGetValue(out var right, out var left)
            ? Either<TLeft, TResult>.Right(selector(right))
            : Either<TLeft, TResult>.Left(left);

    [Pure]
    public Either<TLeft, TResult> SelectMany<TResult>(Func<TRight, Either<TLeft, TResult>> selector)
        where TResult : notnull
        => TryGetValue(out var right, out var left)
            ? selector(right)
            : Either<TLeft, TResult>.Left(left);

    [Pure]
    public Either<TLeft, TResult> SelectMany<TEither, TResult>(Func<TRight, Either<TLeft, TEither>> selector, Func<TRight, TEither, TResult> resultSelector)
        where TEither : notnull
        where TResult : notnull
    {
        if (!TryGetValue(out var right, out var left))
        {
            return Either<TLeft, TResult>.Left(left);
        }

        return selector(right).TryGetValue(out var selectedRight, out var selectedLeft)
            ? Either<TLeft, TResult>.Right(resultSelector(right, selectedRight))
            : Either<TLeft, TResult>.Left(selectedLeft);
    }
}
