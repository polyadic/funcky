namespace Funcky.Monads;

/// <summary>The case of an empty <see cref="Option{TItem}"/>. It lets a <c>switch</c> over an option name both cases:
/// <code>option switch { Some&lt;int&gt;(var number) =&gt; …, None =&gt; … }</code></summary>
/// <remarks><see cref="Option{TItem}.None"/> stays the way to create an empty option; a <see cref="None"/> converts to any option.</remarks>
public readonly struct None : IEquatable<None>
{
    /// <summary>The boxed case that the union value of an empty option reports, so it never allocates.</summary>
    internal static readonly object Boxed = default(None);

    [Pure]
    public static bool operator ==(None left, None right) => true;

    [Pure]
    public static bool operator !=(None left, None right) => false;

    [Pure]
    public bool Equals(None other) => true;

    [Pure]
    public override bool Equals(object? obj) => obj is None;

    [Pure]
    public override int GetHashCode() => 0;

    [Pure]
    public override string ToString() => "None";
}
