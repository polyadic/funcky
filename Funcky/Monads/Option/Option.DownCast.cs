namespace Funcky.Monads;

public readonly partial struct Option<TItem>
{
    /// <summary>Downcasts the item to <typeparamref name="TResult"/>. Returns <c>Some</c> when the item is a
    /// <typeparamref name="TResult"/>, and <c>None</c> when it is not or when the option is already empty.</summary>
    /// <remarks>This is the fluent form of <see cref="DownCast{TResult}.From{TItem}(Option{TItem})"/>. The test is the one of
    /// the <c>is</c> operator: reference conversions, interfaces and unboxing all count, user-defined conversions do not.
    /// An option is a sequence of at most one element, so this is what <c>OfType</c> does on an <see cref="IEnumerable{T}"/>.
    /// To upcast, use <c>Select</c> with an explicit return type: <c>option.Select(object (item) => item)</c>.</remarks>
    /// <example>
    /// <code><![CDATA[
    /// Option<object> option = Option.Some<object>("hello world");
    /// Option<string> text = option.DownCast<string>();    // Some("hello world")
    /// Option<Uri> uri = option.DownCast<Uri>();           // None
    /// ]]></code></example>
    [Pure]
    public Option<TResult> DownCast<TResult>()
        where TResult : notnull
        => _hasItem && _item is TResult result
            ? new Option<TResult>(result)
            : Option<TResult>.None;
}
