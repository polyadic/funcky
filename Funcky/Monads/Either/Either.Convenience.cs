namespace Funcky.Monads;

public readonly partial struct Either<TLeft, TRight>
{
    public static implicit operator Either<TLeft, TRight>(TRight right) => Right(right);

    /// <summary>Converts the left case to an either, so <c>Either.Left(error)</c> works for any right type, also on compilers without union support.</summary>
    public static implicit operator Either<TLeft, TRight>(Left<TLeft> left) => new(left.Value);

    /// <summary>Converts the right case to an either, so <c>Either.Right(value)</c> works for any left type, also on compilers without union support.</summary>
    public static implicit operator Either<TLeft, TRight>(Right<TRight> right) => new(right.Value);

    /// <summary>Transforms the left value. Returns the original value when it's right.</summary>
    [Pure]
    public Either<TResult, TRight> SelectLeft<TResult>(Func<TLeft, TResult> selector)
        where TResult : notnull
        => Match(right: Either<TResult>.Return, left: left => Either<TResult, TRight>.Left(selector(left)));

    /// <summary>Performs a side effect when the either is right and returns the either value again.</summary>
    public Either<TLeft, TRight> Inspect(Action<TRight> inspector)
    {
        Switch(left: NoOperation, right: inspector);
        return this;
    }

    /// <remarks>Careful! This overload discards the left value.</remarks>
    [Pure]
    public Either<TLeft, TRight> OrElse(Either<TLeft, TRight> fallback)
        => Match(left: _ => fallback, right: Either<TLeft>.Return);

    [Pure]
    public Either<TLeft, TRight> OrElse(Func<TLeft, Either<TLeft, TRight>> fallback)
        => Match(left: fallback, right: Either<TLeft>.Return);

    /// <summary>Performs a side effect when the either is left and returns the either value again.</summary>
    public Either<TLeft, TRight> InspectLeft(Action<TLeft> inspector)
    {
        Switch(left: inspector, right: NoOperation);
        return this;
    }

    /// <remarks>Careful! This overload discards the left value.</remarks>
    [Pure]
    public TRight GetOrElse(TRight fallback)
        => Match(left: _ => fallback, right: Identity);

    [Pure]
    public TRight GetOrElse(Func<TLeft, TRight> fallback)
        => Match(left: fallback, right: Identity);

    /// <summary>Converts the either to a validation: the right value is valid, the left value becomes its only error.</summary>
    [Pure]
    public Validation<TLeft, TRight> ToValidation()
        => TryGetValue(out var right, out var left)
            ? Validation<TLeft, TRight>.Valid(right)
            : Validation<TLeft, TRight>.Invalid(left);
}
