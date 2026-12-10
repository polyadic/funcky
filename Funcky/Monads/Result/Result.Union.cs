using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>A result is a union of <see cref="Ok{TValidResult}"/> and <see cref="Monads.Error"/>:
/// <c>result switch { Ok&lt;int&gt;(var number) => …, Error(var exception) => … }</c> is exhaustive, also for a <c>Result&lt;Exception&gt;</c>.</content>
[Union]
public readonly partial struct Result<TValidResult> : Result<TValidResult>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Result{TValidResult}"/> as a union of
    /// <see cref="Ok{TValidResult}"/> and <see cref="Monads.Error"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current case, boxed, or <see langword="null"/> for a <c>default</c> result.</summary>
        object? Value { get; }

        /// <summary><see langword="false"/> only for a <c>default</c> result, which is in no case.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from the successful case: <c>Result&lt;int&gt; result = new Ok&lt;int&gt;(42);</c>.</summary>
        public static Result<TValidResult> Create(Ok<TValidResult> ok) => new(ok.Value);

        /// <summary>The union conversion from the failed case: <c>Result&lt;int&gt; result = Result.Error(exception);</c>. Sets the stack trace like <see cref="Error"/>.</summary>
        #if SET_CURRENT_STACK_TRACE_SUPPORTED
        // Hidden like Error, so that the stack trace starts in the method that converted the exception.
        #if STACK_TRACE_HIDDEN_SUPPORTED
        [System.Diagnostics.StackTraceHidden]
        #else
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        #endif
        #endif
        public static Result<TValidResult> Create(Monads.Error error) => Error(error.Exception);

        bool TryGetValue(out Ok<TValidResult> ok);

        bool TryGetValue(out Monads.Error error);
    }

    // The out value of a TryGetValue that returns false is never read, so it may be the default of a case type.
#pragma warning disable λ1009
    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => _state != State.Uninitialized;

    private object? BoxedValue
        => _state switch
        {
            State.Ok => new Ok<TValidResult>(_result),
            State.Error => new Monads.Error(_error!),
            _ => null,
        };

    bool IUnionMembers.TryGetValue(out Ok<TValidResult> ok)
    {
        ok = _state == State.Ok ? new Ok<TValidResult>(_result) : default;
        return _state == State.Ok;
    }

    bool IUnionMembers.TryGetValue(out Monads.Error error)
    {
        error = _state == State.Error ? new Monads.Error(_error!) : default;
        return _state == State.Error;
    }
#pragma warning restore λ1009
}
