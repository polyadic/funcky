namespace Funcky.Monads;

public readonly partial struct Result<TValidResult>
{
    // The monad operations branch on the state instead of going through Match: a lambda around the selector would
    // capture it and allocate a closure and a delegate on every call.
    [Pure]
    public Result<TResult> Select<TResult>(Func<TValidResult, TResult> selector)
        where TResult : notnull
        => _state switch
        {
            State.Ok => new Result<TResult>(selector(_result)),
            _ => SelectError<TResult>(),
        };

    [Pure]
    public Result<TResult> SelectMany<TResult>(Func<TValidResult, Result<TResult>> selector)
        where TResult : notnull
        => _state switch
        {
            State.Ok => selector(_result),
            _ => SelectError<TResult>(),
        };

    [Pure]
    public Result<TResult> SelectMany<TSelectedResult, TResult>(Func<TValidResult, Result<TSelectedResult>> selector, Func<TValidResult, TSelectedResult, TResult> resultSelector)
        where TSelectedResult : notnull
        where TResult : notnull
    {
        if (_state != State.Ok)
        {
            return SelectError<TResult>();
        }

        // The receiver is passed by reference: the selector can replace the variable it lives in, so read the value first.
        var result = _result;
        var selected = selector(result);
        return selected._state == Result<TSelectedResult>.State.Ok
            ? new Result<TResult>(resultSelector(result, selected._result))
            : selected.SelectError<TResult>();
    }

    /// <summary>Carries an error over to a result of another type, and throws for the invalid default state; never called when ok.</summary>
    private Result<TResult> SelectError<TResult>()
        where TResult : notnull
        => _state switch
        {
            State.Error => new Result<TResult>(_error!),
            State.Uninitialized => throw UninitializedException(),
            _ => throw UnreachableException(),
        };
}
