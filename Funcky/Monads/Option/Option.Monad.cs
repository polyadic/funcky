namespace Funcky.Monads;

public readonly partial struct Option<TItem>
{
    // The monad operations branch on the state instead of going through Match: a lambda around the selector would
    // capture it and allocate a closure and a delegate on every call.
    [Pure]
    public Option<TResult> Select<TResult>(Func<TItem, TResult> selector)
        where TResult : notnull
        => _hasItem
            ? new Option<TResult>(selector(_item))
            : Option<TResult>.None;

    [Pure]
    public Option<TResult> SelectMany<TResult>(Func<TItem, Option<TResult>> selector)
        where TResult : notnull
        => _hasItem
            ? selector(_item)
            : Option<TResult>.None;

    [Pure]
    public Option<TResult> SelectMany<TOption, TResult>(Func<TItem, Option<TOption>> selector, Func<TItem, TOption, TResult> resultSelector)
        where TResult : notnull
        where TOption : notnull
    {
        if (!_hasItem)
        {
            return Option<TResult>.None;
        }

        var selected = selector(_item);
        return selected._hasItem
            ? new Option<TResult>(resultSelector(_item, selected._item))
            : Option<TResult>.None;
    }
}
