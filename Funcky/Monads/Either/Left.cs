using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The left case of an <see cref="Either{TLeft, TRight}"/>. It lets a <c>switch</c> over an either name both sides, even when they have the same type:
/// <code>either switch { Left&lt;string&gt;(var error) =&gt; …, Right&lt;int&gt;(var number) =&gt; … }</code></summary>
/// <remarks>A <see cref="Left{TLeft}"/> converts to an either with any right type, so <c>return Either.Left(error);</c> needs no type arguments.</remarks>
[NonDefaultable]
public readonly struct Left<TLeft> : IEquatable<Left<TLeft>>
    where TLeft : notnull
{
    public Left(TLeft value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Value = value;
    }

    public TLeft Value { get; }

    [Pure]
    public static bool operator ==(Left<TLeft> left, Left<TLeft> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Left<TLeft> left, Left<TLeft> right) => !left.Equals(right);

    public void Deconstruct(out TLeft value) => value = Value;

    [Pure]
    public bool Equals(Left<TLeft> other) => EqualityComparer<TLeft>.Default.Equals(Value, other.Value);

    [Pure]
    public override bool Equals(object? obj) => obj is Left<TLeft> other && Equals(other);

    [Pure]
    public override int GetHashCode() => EqualityComparer<TLeft>.Default.GetHashCode(Value);

    [Pure]
    public override string ToString() => $"Left({Value})";
}
