namespace Funcky.Monads;

public static partial class EitherExtensions
{
    extension<TLeft, TRight>(Either<TLeft, Either<TLeft, TRight>> either)
        where TLeft : notnull
        where TRight : notnull
    {
        [Pure]
        public Either<TLeft, TRight> Flatten()
#pragma warning disable λ1018 // This is the implementation of Flatten.
            => either.SelectMany(Identity);
    }

#pragma warning restore λ1018
    extension<TLeft, TRight>(Either<TLeft, TRight> either)
        where TLeft : notnull
        where TRight : notnull
    {
        /// <summary>Returns the left value or <see cref="Option{TItem}.None()"/> if the <paramref name="either"/> is a right value.</summary>
        [Pure]
        public Option<TLeft> LeftOrNone()
            => either.Match(
                left: Option.Some,
                right: static _ => Option<TLeft>.None);

        /// <summary>Returns the right value or <see cref="Option{TItem}.None()"/> if the <paramref name="either"/> is a left value.</summary>
        [Pure]
        public Option<TRight> RightOrNone()
            => either.Match(
                left: static _ => Option<TRight>.None,
                right: Option.Some);
    }

    extension<TException, TRight>(Either<TException, TRight> either)
        where TException : Exception
        where TRight : notnull
    {
        /// <summary>Converts an either with an exception on the left side to a result: <c>Right(value)</c> becomes <c>Ok(value)</c>, <c>Left(exception)</c> becomes an error.</summary>
        /// <remarks>Sets the stack trace of the exception like <see cref="Result{TValidResult}.Error(Exception)"/> when it has none yet. For another left type, convert it to an exception with
        /// <see cref="Either{TLeft, TRight}.SelectLeft{TResult}"/> first.</remarks>
        [Pure]
        public Result<TRight> ToResult()
            => either.Match(
                left: Result<TRight>.Error,
                right: Result.Ok);
    }
}
