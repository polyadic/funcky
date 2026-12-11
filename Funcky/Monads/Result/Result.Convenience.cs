using System.Runtime.ExceptionServices;

namespace Funcky.Monads;

public readonly partial struct Result<TValidResult>
{
    public static implicit operator Result<TValidResult>(TValidResult result) => Result.Ok(result);

    /// <summary>Converts the successful case to a result, also on compilers without union support.</summary>
    public static implicit operator Result<TValidResult>(Ok<TValidResult> ok) => new(ok.Value);

    /// <summary>Converts the failed case to a result, so <c>Result.Error(exception)</c> works for any value type, also on compilers without
    /// union support. Sets the stack trace of the exception like <see cref="Error(Exception)"/>.</summary>
    #if SET_CURRENT_STACK_TRACE_SUPPORTED
    #if STACK_TRACE_HIDDEN_SUPPORTED
    [System.Diagnostics.StackTraceHidden]
    #else
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    #endif
    #endif
    public static implicit operator Result<TValidResult>(Monads.Error error) => Error(error.Exception);

    /// <summary>Performs a side effect when the result is ok and returns the result again.</summary>
    public Result<TValidResult> Inspect(Action<TValidResult> inspector)
    {
        Switch(ok: inspector, error: NoOperation);
        return this;
    }

    /// <remarks>Careful! This overload discards the exception.</remarks>
    [Pure]
    public Result<TValidResult> OrElse(Result<TValidResult> fallback)
        => Match(error: _ => fallback, ok: Result.Return);

    [Pure]
    public Result<TValidResult> OrElse(Func<Exception, Result<TValidResult>> fallback)
        => Match(error: fallback, ok: Result.Return);

    /// <remarks>Careful! This overload discards the exception.</remarks>
    [Pure]
    public TValidResult GetOrElse(TValidResult fallback)
        => Match(error: _ => fallback, ok: Identity);

    [Pure]
    public TValidResult GetOrElse(Func<Exception, TValidResult> fallback)
        => Match(error: fallback, ok: Identity);

    /// <summary>Performs a side effect when the result is error and returns the result again.</summary>
    public Result<TValidResult> InspectError(Action<Exception> inspector)
    {
        Switch(ok: NoOperation, error: inspector);
        return this;
    }

    /// <summary>Returns the value or <see cref="Option{TItem}.None"/> if the result is an error.</summary>
    /// <remarks>Careful! This discards the exception.</remarks>
    [Pure]
    public Option<TValidResult> OkOrNone()
        => Match(
            error: static _ => Option<TValidResult>.None,
            ok: Option.Some);

    /// <summary>Returns the exception or <see cref="Option{TItem}.None"/> if the result is ok.</summary>
    [Pure]
    public Option<Exception> ErrorOrNone()
        => Match(
            error: Option.Some,
            ok: static _ => Option<Exception>.None);

    /// <summary>Converts the result to an either with the exception on the left side: <c>Ok(value)</c> becomes <c>Right(value)</c>, an error becomes <c>Left(exception)</c>.</summary>
    [Pure]
    public Either<Exception, TValidResult> ToEither()
        => Match(
            error: Either<Exception, TValidResult>.Left,
            ok: Either<Exception, TValidResult>.Right);

    public TValidResult GetOrThrow()
        => GetOrElse(ThrowWithOriginalStackTrace);

    private static TValidResult ThrowWithOriginalStackTrace(Exception exception)
    {
        ExceptionDispatchInfo.Capture(exception).Throw();

        throw new Exception("unreachable", exception);
    }
}
