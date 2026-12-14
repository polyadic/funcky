#pragma warning disable SA1010 // StyleCop support for collection expressions is missing
namespace Funcky.Monads;

public readonly partial struct Option<TItem>
{
    public static implicit operator Option<TItem>(TItem item)
        => Option.Some(item);

    /// <summary>Converts the case with an item to an option, also on compilers without union support.</summary>
    public static implicit operator Option<TItem>(Some<TItem> some)
        => new(some.Value);

    /// <summary>Converts the empty case to an empty option, so <c>Option.None</c> works for any item type, also on compilers without union support.</summary>
    public static implicit operator Option<TItem>(None none)
        => default;

    [Pure]
    public Option<TItem> Where(Func<TItem, bool> predicate)
        => _hasItem && predicate(_item)
            ? this
            : None;

    [Pure]
    public Option<TItem> OrElse(Option<TItem> fallback)
        => Match(none: fallback, some: Option.Some);

    [Pure]
    public Option<TItem> OrElse(Func<Option<TItem>> fallback)
        => Match(none: fallback, some: Option.Some);

    [Pure]
    public TItem GetOrElse(TItem fallback)
        => Match(none: fallback, some: Identity);

    [Pure]
    public TItem GetOrElse(Func<TItem> fallback)
        => Match(none: fallback, some: Identity);

    [Pure]
    public Option<TResult> AndThen<TResult>(Func<TItem, TResult> selector)
        where TResult : notnull
        => Select(selector);

    [Pure]
    public Option<TResult> AndThen<TResult>(Func<TItem, Option<TResult>> selector)
        where TResult : notnull
        => SelectMany(selector);

    /// <summary>
    /// Performs a side effect when the option has a value.
    /// </summary>
    public void AndThen(Action<TItem> action)
        => Switch(none: NoOperation, some: action);

    /// <summary>
    /// Performs a side effect when the option has a value and returns the option again.
    /// This is the <see cref="Option{T}"/> equivalent of <see cref="EnumerableExtensions.Inspect{T}(IEnumerable{T}, Action{T})"/>.
    /// </summary>
    public Option<TItem> Inspect(Action<TItem> inspector)
    {
        AndThen(inspector);
        return this;
    }

    /// <summary>
    /// Performs a side effect when the option has no value (i.e. when the option is <see cref="None"/>) and returns the option again.
    /// </summary>
    public Option<TItem> InspectNone(Action inspector)
    {
        Switch(none: inspector, some: NoOperation);
        return this;
    }

    /// <summary>
    /// Returns an <see cref="IEnumerable{T}"/> that yields exactly one value when the option
    /// has an item and nothing when the option is empty.
    /// </summary>
    [Pure]
    public IEnumerable<TItem> ToEnumerable()
        => Match(
            none: [],
            some: Enumerable.Return);

    /// <summary>Converts the option to a result: <c>Some(item)</c> becomes <c>Ok(item)</c>, <c>None</c> becomes an error with <paramref name="error"/>.</summary>
    /// <remarks>Sets the stack trace of <paramref name="error"/> like <see cref="Result{TValidResult}.Error(Exception)"/> when the option is empty and the exception has none yet.</remarks>
    #if SET_CURRENT_STACK_TRACE_SUPPORTED
    #if STACK_TRACE_HIDDEN_SUPPORTED
    [System.Diagnostics.StackTraceHidden]
    #else
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    #endif
    #endif
    [Pure]
    public Result<TItem> ToResult(Exception error)
        => _hasItem
            ? Result.Ok(_item)
            : Result<TItem>.Error(error);

    /// <summary>Converts the option to a result: <c>Some(item)</c> becomes <c>Ok(item)</c>, <c>None</c> becomes an error with the exception that <paramref name="error"/> creates.</summary>
    /// <remarks><paramref name="error"/> is only called when the option is empty. Sets the stack trace of the exception like <see cref="Result{TValidResult}.Error(Exception)"/> when it has none yet.</remarks>
    #if SET_CURRENT_STACK_TRACE_SUPPORTED
    #if STACK_TRACE_HIDDEN_SUPPORTED
    [System.Diagnostics.StackTraceHidden]
    #else
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    #endif
    #endif
    [Pure]
    public Result<TItem> ToResult(Func<Exception> error)
        => _hasItem
            ? Result.Ok(_item)
            : Result<TItem>.Error(error());
}
