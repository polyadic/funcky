namespace Funcky;

/// <summary>Functions to downcast monad values. The instance methods <c>DownCast</c> on <see cref="Option{TItem}"/>,
/// <see cref="Result{TValidResult}"/> and <see cref="Either{TLeft,TRight}"/> do the same in a fluent chain.</summary>
public static class DownCast<TResult>
    where TResult : class
{
    /// <summary>Downcasts the <c>Some</c> value inside the <c>Option</c> to <typeparamref name="TResult"/>.
    /// If the cast fails, <c>None</c> is returned.</summary>
    /// <remarks>Same as <see cref="Option{TItem}.DownCast{TResult}"/>, which reads better in a chain.</remarks>
    public static Option<TResult> From<TItem>(Option<TItem> option)
        where TItem : class
        => option.DownCast<TResult>();

    /// <summary>Downcasts the <c>Ok</c> value inside the <c>Result</c> to <typeparamref name="TResult"/>.
    /// If the cast fails, an <c>Error</c> value containing a <see cref="InvalidCastException"/> is returned.</summary>
    /// <remarks>Same as <see cref="Result{TValidResult}.DownCast{TResult}"/>, which reads better in a chain.</remarks>
    public static Result<TResult> From<TItem>(Result<TItem> result)
        where TItem : class
        => result.DownCast<TResult>();

    /// <summary>Downcasts the <c>Right</c> value inside the <c>Either</c> to <typeparamref name="TResult"/>.
    /// If the cast fails, a <c>Left</c> value with the result from calling <paramref name="failedCast"/> is returned.</summary>
    /// <remarks>Same as <see cref="Either{TLeft,TRight}.DownCast{TResult}"/>, which reads better in a chain.</remarks>
    public static Either<TLeft, TResult> From<TLeft, TRight>(Either<TLeft, TRight> either, Func<TLeft> failedCast)
        where TRight : class
        where TLeft : notnull
        => either.DownCast<TResult>(failedCast);
}
