#if STACK_TRACE_HIDDEN_SUPPORTED
using System.Diagnostics;
#endif

namespace Funcky.Monads;

public readonly partial struct Result<TValidResult>
{
    /// <summary>Downcasts the value to <typeparamref name="TResult"/>. Returns <c>Ok</c> when the value is a
    /// <typeparamref name="TResult"/>, and an <c>Error</c> with an <see cref="InvalidCastException"/> when it is not.
    /// An existing error is passed on unchanged.</summary>
    /// <remarks>This is the fluent form of <see cref="DownCast{TResult}.From{TItem}(Result{TItem})"/>. The test is the one of
    /// the <c>is</c> operator: reference conversions, interfaces and unboxing all count, user-defined conversions do not.
    /// The stack trace of the <see cref="InvalidCastException"/> starts in the method that called <c>DownCast</c>.
    /// To upcast, use <c>Select</c> with an explicit return type: <c>result.Select(object (value) => value)</c>.</remarks>
    /// <example>
    /// <code><![CDATA[
    /// Result<object> result = Result.Ok<object>("hello world");
    /// Result<string> text = result.DownCast<string>();    // Ok("hello world")
    /// Result<Uri> uri = result.DownCast<Uri>();           // Error(InvalidCastException)
    /// ]]></code></example>
    [Pure]
    #if STACK_TRACE_HIDDEN_SUPPORTED
    [StackTraceHidden]
    #endif
    public Result<TResult> DownCast<TResult>()
        where TResult : notnull
        => _state switch
        {
            State.Ok when _result is TResult result => new Result<TResult>(result),
            State.Ok => Result<TResult>.Error(new InvalidCastException($"Unable to cast object of type '{_result.GetType()}' to type '{typeof(TResult)}'.")),
            _ => SelectError<TResult>(),
        };
}
