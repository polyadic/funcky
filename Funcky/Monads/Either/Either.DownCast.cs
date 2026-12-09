namespace Funcky.Monads;

public readonly partial struct Either<TLeft, TRight>
{
    /// <summary>Downcasts the right value to <typeparamref name="TResult"/>. Returns <c>Right</c> when the value is a
    /// <typeparamref name="TResult"/>, and <c>Left</c> with the result of <paramref name="failedCast"/> when it is not.
    /// An existing left value is passed on unchanged.</summary>
    /// <param name="failedCast">Produces the left value when the cast fails. It is only called in that case.</param>
    /// <remarks>This is the fluent form of <see cref="DownCast{TResult}.From{TLeft,TRight}(Either{TLeft,TRight},Func{TLeft})"/>.
    /// The test is the one of the <c>is</c> operator: reference conversions, interfaces and unboxing all count,
    /// user-defined conversions do not. To downcast the left value, go through <c>Flip</c>, and to upcast, use
    /// <c>Select</c> with an explicit return type: <c>either.Select(object (right) => right)</c>.</remarks>
    /// <example>
    /// <code><![CDATA[
    /// Either<string, object> either = Either<string, object>.Right("hello world");
    /// Either<string, string> text = either.DownCast<string>(failedCast: () => "not a string"); // Right("hello world")
    /// Either<string, Uri> uri = either.DownCast<Uri>(failedCast: () => "not a URI");           // Left("not a URI")
    /// ]]></code></example>
    [Pure]
    public Either<TLeft, TResult> DownCast<TResult>(Func<TLeft> failedCast)
        where TResult : notnull
        => TryGetValue(out var right, out var left)
            ? right is TResult result
                ? Either<TLeft, TResult>.Right(result)
                : Either<TLeft, TResult>.Left(failedCast())
            : Either<TLeft, TResult>.Left(left);
}
