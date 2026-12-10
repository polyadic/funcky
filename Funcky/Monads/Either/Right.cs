using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The right case of an <see cref="Either{TLeft, TRight}"/>. It lets a <c>switch</c> over an either name both sides, even when they have the same type:
/// <code>either switch { Left&lt;string&gt;(var error) =&gt; …, Right&lt;int&gt;(var number) =&gt; … }</code></summary>
/// <remarks>A <see cref="Right{TRight}"/> converts to an either with any left type: <c>return Either.Right(value);</c>.</remarks>
[NonDefaultable]
public readonly struct Right<TRight> : IEquatable<Right<TRight>>
    where TRight : notnull
{
    public Right(TRight value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Value = value;
    }

    public TRight Value { get; }

    [Pure]
    public static bool operator ==(Right<TRight> left, Right<TRight> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Right<TRight> left, Right<TRight> right) => !left.Equals(right);

    public void Deconstruct(out TRight value) => value = Value;

    [Pure]
    public bool Equals(Right<TRight> other) => EqualityComparer<TRight>.Default.Equals(Value, other.Value);

    [Pure]
    public override bool Equals(object? obj) => obj is Right<TRight> other && Equals(other);

    [Pure]
    public override int GetHashCode() => EqualityComparer<TRight>.Default.GetHashCode(Value);

    [Pure]
    public override string ToString() => $"Right({Value})";
}
