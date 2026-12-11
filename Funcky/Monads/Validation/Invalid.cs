using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The invalid case of a <see cref="Validation{TError, TValid}"/>, with at least one error, for an exhaustive <c>switch</c>:
/// <code>validation switch { Valid&lt;Order&gt;(var order) =&gt; …, Invalid&lt;string&gt;(var errors) =&gt; … }</code></summary>
/// <remarks>An <see cref="Invalid{TError}"/> converts to a validation with any valid type: <c>return Validation.Invalid("The name is missing");</c>.</remarks>
[NonDefaultable]
public readonly struct Invalid<TError> : IEquatable<Invalid<TError>>
    where TError : notnull
{
    private readonly NonEmpty<TError>? _errors;

    public Invalid(NonEmpty<TError> errors)
    {
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));
    }

    /// <summary>The errors, at least one, in the order in which they were found.</summary>
    public NonEmpty<TError> Errors
        => _errors ?? throw new NotSupportedException("Invalid constructed via default instead of Validation.Invalid");

    [Pure]
    public static bool operator ==(Invalid<TError> left, Invalid<TError> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Invalid<TError> left, Invalid<TError> right) => !left.Equals(right);

    public void Deconstruct(out NonEmpty<TError> errors) => errors = Errors;

    [Pure]
    public bool Equals(Invalid<TError> other) => Equals(_errors, other._errors);

    [Pure]
    public override bool Equals(object? obj) => obj is Invalid<TError> other && Equals(other);

    [Pure]
    public override int GetHashCode() => _errors?.GetHashCode() ?? 0;

    [Pure]
    public override string ToString() => _errors is null ? "Invalid()" : $"Invalid({string.Join(", ", _errors)})";
}
