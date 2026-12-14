namespace Funcky.Monads;

public readonly partial struct Validation<TError, TValid>
{
    public static implicit operator Validation<TError, TValid>(TValid valid) => Valid(valid);

    /// <summary>Converts the valid case to a validation, so <c>Validation.Valid(value)</c> works for any error type, also on compilers without union support.</summary>
    public static implicit operator Validation<TError, TValid>(Valid<TValid> valid) => new(valid.Value);

    /// <summary>Converts the invalid case to a validation, so <c>Validation.Invalid(error)</c> works for any valid type, also on compilers without union support.</summary>
    public static implicit operator Validation<TError, TValid>(Invalid<TError> invalid) => new(invalid.Errors);

    /// <summary>Transforms every error. Returns the valid value unchanged.</summary>
    [Pure]
    public Validation<TResult, TValid> SelectErrors<TResult>(Func<TError, TResult> selector)
        where TResult : notnull
        => TryGetValue(out var valid, out var errors)
            ? Validation<TResult, TValid>.Valid(valid)
            : Validation<TResult, TValid>.Invalid(errors.Select(error => selector(error) ?? throw new InvalidOperationException($"The {nameof(selector)} of {nameof(SelectErrors)} returned null.")));

    /// <summary>Returns the valid value, or <paramref name="fallback"/> when the validation is invalid.</summary>
    /// <remarks>Careful! This overload discards the errors.</remarks>
    [Pure]
    public TValid GetOrElse(TValid fallback)
        => TryGetValue(out var valid, out _)
            ? valid
            : fallback;

    /// <summary>Returns the valid value, or the value that <paramref name="fallback"/> computes from the errors.</summary>
    [Pure]
    public TValid GetOrElse(Func<NonEmpty<TError>, TValid> fallback)
        => TryGetValue(out var valid, out var errors)
            ? valid
            : fallback(errors);

    /// <summary>Returns the valid value, or None when the validation is invalid.</summary>
    [Pure]
    public Option<TValid> ValidOrNone()
        => TryGetValue(out var valid, out _)
            ? valid
            : Option<TValid>.None;

    /// <summary>Returns the errors, or None when the validation is valid.</summary>
    [Pure]
    public Option<NonEmpty<TError>> ErrorsOrNone()
        => TryGetValue(out _, out var errors)
            ? Option<NonEmpty<TError>>.None
            : errors;

    /// <summary>Converts the validation to an either with all errors on the left side.</summary>
    [Pure]
    public Either<NonEmpty<TError>, TValid> ToEither()
        => TryGetValue(out var valid, out var errors)
            ? Either<NonEmpty<TError>, TValid>.Right(valid)
            : Either<NonEmpty<TError>, TValid>.Left(errors);

    /// <summary>Performs a side effect when the validation is valid and returns the validation again.</summary>
    public Validation<TError, TValid> Inspect(Action<TValid> inspector)
    {
        // A copy, because the inspector could reassign the variable on which this method was called.
        var self = this;

        if (self.TryGetValue(out var valid, out _))
        {
            inspector(valid);
        }

        return self;
    }

    /// <summary>Performs a side effect when the validation is invalid and returns the validation again.</summary>
    public Validation<TError, TValid> InspectErrors(Action<NonEmpty<TError>> inspector)
    {
        var self = this;

        if (!self.TryGetValue(out _, out var errors))
        {
            inspector(errors);
        }

        return self;
    }
}
