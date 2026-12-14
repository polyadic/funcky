using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The valid case of a <see cref="Validation{TError, TValid}"/>, for an exhaustive <c>switch</c>:
/// <code>validation switch { Valid&lt;Order&gt;(var order) =&gt; …, Invalid&lt;string&gt;(var errors) =&gt; … }</code></summary>
/// <remarks>A <see cref="Valid{TValid}"/> converts to a validation with any error type: <c>return Validation.Valid(order);</c>.</remarks>
[NonDefaultable]
public readonly struct Valid<TValid> : IEquatable<Valid<TValid>>
    where TValid : notnull
{
    public Valid(TValid value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Value = value;
    }

    public TValid Value { get; }

    [Pure]
    public static bool operator ==(Valid<TValid> left, Valid<TValid> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Valid<TValid> left, Valid<TValid> right) => !left.Equals(right);

    public void Deconstruct(out TValid value) => value = Value;

    [Pure]
    public bool Equals(Valid<TValid> other) => EqualityComparer<TValid>.Default.Equals(Value, other.Value);

    [Pure]
    public override bool Equals(object? obj) => obj is Valid<TValid> other && Equals(other);

    [Pure]
    public override int GetHashCode() => EqualityComparer<TValid>.Default.GetHashCode(Value);

    [Pure]
    public override string ToString() => $"Valid({Value})";
}
