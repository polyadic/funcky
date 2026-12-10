using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The successful case of a <see cref="Result{TValidResult}"/>. It lets a <c>switch</c> over a result name both cases:
/// <code>result switch { Ok&lt;int&gt;(var number) =&gt; …, Error(var exception) =&gt; … }</code></summary>
/// <remarks>An <see cref="Ok{TValidResult}"/> converts to a result of its value type. <see cref="Result.Ok{TValidResult}(TValidResult)"/> stays the way to create one.</remarks>
[NonDefaultable]
public readonly struct Ok<TValidResult> : IEquatable<Ok<TValidResult>>
    where TValidResult : notnull
{
    public Ok(TValidResult value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Value = value;
    }

    public TValidResult Value { get; }

    [Pure]
    public static bool operator ==(Ok<TValidResult> left, Ok<TValidResult> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Ok<TValidResult> left, Ok<TValidResult> right) => !left.Equals(right);

    public void Deconstruct(out TValidResult value) => value = Value;

    [Pure]
    public bool Equals(Ok<TValidResult> other) => EqualityComparer<TValidResult>.Default.Equals(Value, other.Value);

    [Pure]
    public override bool Equals(object? obj) => obj is Ok<TValidResult> other && Equals(other);

    [Pure]
    public override int GetHashCode() => EqualityComparer<TValidResult>.Default.GetHashCode(Value);

    [Pure]
    public override string ToString() => $"Ok({Value})";
}
