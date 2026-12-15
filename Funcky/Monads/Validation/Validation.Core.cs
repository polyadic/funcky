using System.Diagnostics.CodeAnalysis;
using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>Either a valid value or at least one error. Unlike <see cref="Either{TLeft, TRight}"/> it does not stop at the
/// first error: <see cref="Validation.Zip{TError, T1, T2, TResult}(Validation{TError, T1}, Validation{TError, T2}, Func{T1, T2, TResult})"/>
/// combines independent validations and collects the errors of all of them.</summary>
/// <remarks>
/// <para>There is no <c>SelectMany</c>, so query syntax with several <c>from</c> clauses does not compile: it would have to stop at the
/// first error, because each step needs the value of the previous one. Use <see cref="Then{TResult}"/> for such a dependent step,
/// and <c>Zip</c> for independent ones.</para>
/// <para>Validation values constructed using <c>default</c> are in an invalid state. Any attempt to perform actions on such a value
/// will throw a <see cref="NotSupportedException"/>, except <see cref="Equals(Validation{TError, TValid})"/>, <see cref="GetHashCode"/>
/// and <see cref="ToString"/>, which are total.</para>
/// </remarks>
/// <typeparam name="TError">The type of a single error.</typeparam>
/// <typeparam name="TValid">The type of the valid value.</typeparam>
[NonDefaultable]
#if JSON_CONVERTER_OPEN_GENERIC
[System.Text.Json.Serialization.JsonConverter(typeof(ValidationJsonConverter<,>))]
#endif
public readonly partial struct Validation<TError, TValid> : IEquatable<Validation<TError, TValid>>, IValidation
    where TError : notnull
    where TValid : notnull
{
    private readonly TValid _valid;
    private readonly NonEmpty<TError>? _errors;
    private readonly State _state;

    private Validation(TValid valid)
    {
        if (valid is null)
        {
            throw new ArgumentNullException(nameof(valid));
        }

        _valid = valid;
        _errors = null;
        _state = State.Valid;
    }

    private Validation(NonEmpty<TError> errors)
    {
        _valid = default!;
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));
        _state = State.Invalid;
    }

    private enum State : byte
    {
        Uninitialized,
        Valid,
        Invalid,
    }

    [Pure]
    public static bool operator ==(Validation<TError, TValid> left, Validation<TError, TValid> right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Validation<TError, TValid> left, Validation<TError, TValid> right) => !left.Equals(right);

    [Pure]
    public static Validation<TError, TValid> Valid(TValid valid) => new(valid);

    [Pure]
    public static Validation<TError, TValid> Invalid(TError error)
        => new(NonEmpty.Create(error ?? throw new ArgumentNullException(nameof(error))));

    [Pure]
    public static Validation<TError, TValid> Invalid(NonEmpty<TError> errors) => new(errors);

    [Pure]
    [UseWithArgumentNames]
    public TMatchResult Match<TMatchResult>(Func<NonEmpty<TError>, TMatchResult> invalid, Func<TValid, TMatchResult> valid)
        => TryGetValue(out var validValue, out var errors)
            ? valid(validValue)
            : invalid(errors);

    [UseWithArgumentNames]
    public void Switch(Action<NonEmpty<TError>> invalid, Action<TValid> valid)
    {
        if (TryGetValue(out var validValue, out var errors))
        {
            valid(validValue);
        }
        else
        {
            invalid(errors);
        }
    }

    [Pure]
    public override bool Equals(object? obj)
        => obj is Validation<TError, TValid> other && Equals(other);

    [Pure]
    public bool Equals(Validation<TError, TValid> other)
        => _state == other._state
            && _state switch
            {
                // Only the field of the active state is compared: the other one holds a default value that the equality of a
                // struct type might not expect.
                State.Valid => EqualityComparer<TValid>.Default.Equals(_valid, other._valid),
                State.Invalid => _errors!.Equals(other._errors),
                _ => true,
            };

    [Pure]
    public override int GetHashCode()
        => _state switch
        {
            State.Valid => _valid.GetHashCode(),
            State.Invalid => _errors!.GetHashCode(),
            _ => 0,
        };

    [Pure]
    public override string ToString()
        => _state switch
        {
            State.Valid => $"Valid({_valid})",
            State.Invalid => $"Invalid({string.Join(", ", _errors!)})",
            _ => "Uninitialized",
        };

    void IValidation.InternalImplementationOnly()
    {
    }

    [Pure]
    [UseWithArgumentNames]
    internal TMatchResult Match<TMatchResult>(Func<TMatchResult> uninitialized, Func<NonEmpty<TError>, TMatchResult> invalid, Func<TValid, TMatchResult> valid)
        => _state switch
        {
            State.Valid => valid(_valid),
            State.Invalid => invalid(_errors!),
            State.Uninitialized => uninitialized(),
            _ => throw new NotSupportedException($"Unreachable: Enum variant {_state} is not handled"),
        };

    private bool TryGetValue([NotNullWhen(true)] out TValid? valid, [NotNullWhen(false)] out NonEmpty<TError>? errors)
    {
        valid = _valid;
        errors = _errors;
        return _state switch
        {
            State.Valid => true,
            State.Invalid => false,
            State.Uninitialized => throw new NotSupportedException($"Validation constructed via default instead of a factory function ({nameof(Validation)}.{nameof(Validation.Valid)} or {nameof(Validation)}.{nameof(Validation.Invalid)})"),
            _ => throw new NotSupportedException($"Unreachable: Enum variant {_state} is not handled"),
        };
    }
}

public static class Validation<TError>
    where TError : notnull
{
    [Pure]
    public static Validation<TError, TValid> Return<TValid>(TValid valid)
        where TValid : notnull
        => Validation<TError, TValid>.Valid(valid);
}

/// <summary>Creates the cases of a <see cref="Validation{TError, TValid}"/> with only the type of the given case, so the other type comes
/// from the target: <c>Validation&lt;string, Order&gt; Check(…) => Validation.Invalid("The order has no lines");</c>. It also combines
/// independent validations with <c>Zip</c>, which collects the errors of all of them.</summary>
public static partial class Validation
{
    /// <summary>Creates the valid case, which converts to a validation with any error type.</summary>
    [Pure]
    public static Valid<TValid> Valid<TValid>(TValid valid)
        where TValid : notnull
        => new(valid);

    /// <summary>Creates the invalid case with one error, which converts to a validation with any valid type.</summary>
    [Pure]
    public static Invalid<TError> Invalid<TError>(TError error)
        where TError : notnull
        => new(NonEmpty.Create(error ?? throw new ArgumentNullException(nameof(error))));

    /// <summary>Creates the invalid case with the given errors, which converts to a validation with any valid type.</summary>
    [Pure]
    public static Invalid<TError> Invalid<TError>(NonEmpty<TError> errors)
        where TError : notnull
        => new(errors);
}
