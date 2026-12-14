using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>A validation is a union of <see cref="Valid{TValid}"/> and <see cref="Invalid{TError}"/>:
/// <c>validation switch { Valid&lt;Order&gt;(var order) => …, Invalid&lt;string&gt;(var errors) => … }</c> is exhaustive.</content>
[Union]
public readonly partial struct Validation<TError, TValid> : Validation<TError, TValid>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Validation{TError, TValid}"/> as a union of
    /// <see cref="Valid{TValid}"/> and <see cref="Invalid{TError}"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current case, boxed, or <see langword="null"/> for a <c>default</c> validation.</summary>
        object? Value { get; }

        /// <summary><see langword="false"/> only for a <c>default</c> validation, which is in no case.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from the valid case: <c>Validation&lt;string, int&gt; validation = Validation.Valid(42);</c>.</summary>
        public static Validation<TError, TValid> Create(Valid<TValid> valid) => new(valid.Value);

        /// <summary>The union conversion from the invalid case: <c>Validation&lt;string, int&gt; validation = Validation.Invalid("error");</c>.</summary>
        public static Validation<TError, TValid> Create(Invalid<TError> invalid) => new(invalid.Errors);

        bool TryGetValue(out Valid<TValid> valid);

        bool TryGetValue(out Invalid<TError> invalid);
    }

    // The out value of a TryGetValue that returns false is never read, so it may be the default of a case type.
#pragma warning disable λ1009
    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => _state != State.Uninitialized;

    private object? BoxedValue
        => _state switch
        {
            State.Valid => new Valid<TValid>(_valid),
            State.Invalid => new Invalid<TError>(_errors!),
            _ => null,
        };

    bool IUnionMembers.TryGetValue(out Valid<TValid> valid)
    {
        valid = _state == State.Valid ? new Valid<TValid>(_valid) : default;
        return _state == State.Valid;
    }

    bool IUnionMembers.TryGetValue(out Invalid<TError> invalid)
    {
        invalid = _state == State.Invalid ? new Invalid<TError>(_errors!) : default;
        return _state == State.Invalid;
    }
#pragma warning restore λ1009
}
