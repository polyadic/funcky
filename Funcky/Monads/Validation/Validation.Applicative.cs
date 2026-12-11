namespace Funcky.Monads;

public readonly partial struct Validation<TError, TValid>
{
    // These operations branch on the state instead of going through Match, so they allocate no closure.
    // TryGetValue throws for a default value, like Match.

    /// <summary>Transforms the valid value. Returns the errors unchanged when the validation is invalid.</summary>
    [Pure]
    public Validation<TError, TResult> Select<TResult>(Func<TValid, TResult> selector)
        where TResult : notnull
        => TryGetValue(out var valid, out var errors)
            ? Validation<TError, TResult>.Valid(selector(valid))
            : Validation<TError, TResult>.Invalid(errors);

    /// <summary>Continues with a validation that needs the valid value, for example a range check after parsing.
    /// Like <c>SelectMany</c> on <see cref="Either{TLeft, TRight}"/> it stops at the first error: <paramref name="next"/> is not called
    /// when this validation is invalid. Use <c>Zip</c> for validations that do not depend on each other, which collects all errors.</summary>
    [Pure]
    public Validation<TError, TResult> Then<TResult>(Func<TValid, Validation<TError, TResult>> next)
        where TResult : notnull
        => TryGetValue(out var valid, out var errors)
            ? next(valid)
            : Validation<TError, TResult>.Invalid(errors);

    /// <summary>Combines this validation with an independent one. The result is valid when both are; otherwise it has the errors of
    /// both, this validation's first.</summary>
    [Pure]
    public Validation<TError, (TValid First, TOther Second)> Zip<TOther>(Validation<TError, TOther> other)
        where TOther : notnull
        => Zip(other, static (valid, otherValid) => (valid, otherValid));

    /// <summary>Combines this validation with an independent one and projects both valid values. The result is valid when both are;
    /// otherwise it has the errors of both, this validation's first, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public Validation<TError, TResult> Zip<TOther, TResult>(Validation<TError, TOther> other, Func<TValid, TOther, TResult> resultSelector)
        where TOther : notnull
        where TResult : notnull
    {
        var isValid = TryGetValue(out var valid, out var errors);
        var otherIsValid = other.TryGetValue(out var otherValid, out var otherErrors);

        return (isValid, otherIsValid) switch
        {
            (true, true) => Validation<TError, TResult>.Valid(resultSelector(valid!, otherValid!)),
            (true, false) => Validation<TError, TResult>.Invalid(otherErrors!),
            (false, true) => Validation<TError, TResult>.Invalid(errors!),
            (false, false) => Validation<TError, TResult>.Invalid(errors!.Concat(otherErrors!)),
        };
    }
}
