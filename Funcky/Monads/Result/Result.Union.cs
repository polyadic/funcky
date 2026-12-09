using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>A result is a union of its value and an <see cref="Exception"/>: <c>result switch { T value => …, Exception error => … }</c> is exhaustive. For a <c>Result&lt;Exception&gt;</c> a type pattern cannot tell the cases apart and always tests the value; use
/// <c>Match</c> there.</content>
[Union]
public readonly partial struct Result<TValidResult> : Result<TValidResult>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Result{TValidResult}"/> as a union of
    /// <typeparamref name="TValidResult"/> and <see cref="Exception"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The value or the exception, boxed, or <see langword="null"/> for a <c>default</c> result.</summary>
        object? Value { get; }

        /// <summary><see langword="false"/> only for a <c>default</c> result, which is in no case.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from a value: <c>Result&lt;int&gt; result = 42;</c>.</summary>
        public static Result<TValidResult> Create(TValidResult result) => new(result);

        /// <summary>The union conversion from an exception: <c>Result&lt;int&gt; result = exception;</c>. Sets the stack trace like <see cref="Error"/>.</summary>
        #if SET_CURRENT_STACK_TRACE_SUPPORTED
        // Hidden like Error, so that the stack trace starts in the method that converted the exception.
        #if STACK_TRACE_HIDDEN_SUPPORTED
        [System.Diagnostics.StackTraceHidden]
        #else
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        #endif
        #endif
        public static Result<TValidResult> Create(Exception error) => Error(error);

        bool TryGetValue([NotNullWhen(true)] out TValidResult? result);

        bool TryGetValue([NotNullWhen(true)] out Exception? error);
    }

    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => _state != State.Uninitialized;

    private object? BoxedValue
        => _state switch
        {
            State.Ok => _result,
            State.Error => _error,
            _ => null,
        };

    bool IUnionMembers.TryGetValue([NotNullWhen(true)] out TValidResult? result)
    {
        result = _state == State.Ok ? _result : default;
        return _state == State.Ok;
    }

    bool IUnionMembers.TryGetValue([NotNullWhen(true)] out Exception? error)
    {
        error = _state == State.Error ? _error : null;
        return _state == State.Error;
    }
}
