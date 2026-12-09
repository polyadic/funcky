using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The case of an <see cref="Option{TItem}"/> with an item. It lets a <c>switch</c> over an option name both cases:
/// <code>option switch { Some&lt;int&gt;(var number) =&gt; …, None =&gt; … }</code></summary>
/// <remarks>A <see cref="Some{TItem}"/> converts to an option of its item type. <see cref="Option.Some{TItem}(TItem)">Option.Some</see> stays the way to create one.</remarks>
[NonDefaultable]
public readonly struct Some<TItem> : IEquatable<Some<TItem>>
    where TItem : notnull
{
    public Some(TItem value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Value = value;
    }

    public TItem Value { get; }

    [Pure]
    public static bool operator ==(Some<TItem> left, Some<TItem> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Some<TItem> left, Some<TItem> right) => !left.Equals(right);

    public void Deconstruct(out TItem value) => value = Value;

    [Pure]
    public bool Equals(Some<TItem> other) => EqualityComparer<TItem>.Default.Equals(Value, other.Value);

    [Pure]
    public override bool Equals(object? obj) => obj is Some<TItem> other && Equals(other);

    [Pure]
    public override int GetHashCode() => EqualityComparer<TItem>.Default.GetHashCode(Value);

    [Pure]
    public override string ToString() => $"Some({Value})";
}
