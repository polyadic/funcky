using Funcky.Internal.Validators;

namespace Funcky.Monads;

/// <summary>A computation that runs in a loop instead of on the call stack, so that a deeply recursive function does not throw a
/// <see cref="StackOverflowException"/>: C# does not eliminate tail calls. Build it with <see cref="Trampoline.Done{T}"/> and
/// <see cref="Trampoline.Call{T}"/>, combine it with <see cref="Select{TResult}"/> and <see cref="SelectMany{TResult}"/>, and run it with <see cref="Run"/>.</summary>
/// <remarks><para>Every step allocates (a node and usually a closure), so a trampoline is slower than a loop. Use it where the
/// recursive form is the clearer one and the depth is unbounded or large; see the trampoline chapter of the documentation.</para>
/// <para>A trampoline describes a computation; it holds no result. <see cref="Run"/> executes it, and every call executes it again.</para></remarks>
/// <typeparam name="T">The type of the result.</typeparam>
public abstract class Trampoline<T>
    where T : notnull
{
    // Nobody outside Funcky can derive: the cases are the private nested classes below.
    private protected Trampoline()
    {
    }

    /// <summary>Runs the computation to its end and returns the result. The stack depth stays constant, however deep the recursion is.</summary>
    /// <exception cref="InvalidOperationException">A step of the computation returned <see langword="null"/> instead of a trampoline.</exception>
    public T Run()
    {
        var current = this;

        while (true)
        {
            if (current is DoneStep done)
            {
                return done.Value;
            }

            current = Checked(current.Step());
        }
    }

    /// <summary>Transforms the result of the computation.</summary>
    [Pure]
    public Trampoline<TResult> Select<TResult>(Func<T, TResult> selector)
        where TResult : notnull
    {
        ArgumentValidator.NotNull(selector);

        return new Trampoline<TResult>.BindStep<T>(this, value => Trampoline.Done(selector(value)));
    }

    /// <summary>Continues the computation with the next one, which needs its result. Like <see cref="Trampoline.Call{T}"/> this is
    /// stack-safe, also for recursion that is not a tail call, such as
    /// <c>from a in Trampoline.Call(() => Fib(n - 1)) from b in Trampoline.Call(() => Fib(n - 2)) select a + b</c>. The recursive calls go into
    /// <see cref="Trampoline.Call{T}"/>: <c>from a in Fib(n - 1)</c> would evaluate the recursion before the trampoline runs.</summary>
    [Pure]
    public Trampoline<TResult> SelectMany<TResult>(Func<T, Trampoline<TResult>> selector)
        where TResult : notnull
        => new Trampoline<TResult>.BindStep<T>(this, ArgumentValidator.NotNull(selector));

    /// <summary>Continues the computation with the next one and projects both results. This overload makes query syntax with several
    /// <c>from</c> clauses work.</summary>
    [Pure]
    public Trampoline<TResult> SelectMany<TSelected, TResult>(Func<T, Trampoline<TSelected>> selector, Func<T, TSelected, TResult> resultSelector)
        where TSelected : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(selector);
        ArgumentValidator.NotNull(resultSelector);

        return SelectMany(value => Checked(selector(value)).Select(selected => resultSelector(value, selected)));
    }

    internal static Trampoline<T> CreateDone(T value) => new DoneStep(value);

    internal static Trampoline<T> CreateCall(Func<Trampoline<T>> next) => new CallStep(next);

    /// <summary>One step towards the result. Never recurses, so every step uses a constant amount of stack.</summary>
    private protected abstract Trampoline<T> Step();

    /// <summary>One step of <c>this.SelectMany(continuation)</c>. A source that is a bind itself is re-associated,
    /// <c>(m >>= f) >>= g</c> to <c>m >>= (x => f(x) >>= g)</c>, so a long chain of binds is unwound one level per step.</summary>
    private protected abstract Trampoline<TResult> StepBind<TResult>(Func<T, Trampoline<TResult>> continuation)
        where TResult : notnull;

    /// <summary>Rejects a step that user code returned as <see langword="null"/>. Every place that takes a step from user code checks it, so a
    /// null step fails with this exception also inside a composition, where it would otherwise surface as a <see cref="NullReferenceException"/> later.</summary>
    private static TStep Checked<TStep>(TStep? step)
        where TStep : class
        => step ?? throw new InvalidOperationException("A step of the trampoline returned null instead of a trampoline.");

    private sealed class DoneStep(T value) : Trampoline<T>
    {
        public T Value { get; } = value;

        private protected override Trampoline<T> Step() => this;

        private protected override Trampoline<TResult> StepBind<TResult>(Func<T, Trampoline<TResult>> continuation)
            => Checked(continuation(Value));
    }

    private sealed class CallStep(Func<Trampoline<T>> next) : Trampoline<T>
    {
        private protected override Trampoline<T> Step() => Checked(next());

        private protected override Trampoline<TResult> StepBind<TResult>(Func<T, Trampoline<TResult>> continuation)
            => new Trampoline<TResult>.BindStep<T>(Checked(next()), continuation);
    }

    private sealed class BindStep<TSource>(Trampoline<TSource> source, Func<TSource, Trampoline<T>> selector) : Trampoline<T>
        where TSource : notnull
    {
        private protected override Trampoline<T> Step() => source.StepBind(selector);

        private protected override Trampoline<TResult> StepBind<TResult>(Func<T, Trampoline<TResult>> continuation)
            => new Trampoline<TResult>.BindStep<TSource>(source, value => new Trampoline<TResult>.BindStep<T>(Checked(selector(value)), continuation));
    }
}

/// <summary>Creates the steps of a <see cref="Trampoline{T}"/>.</summary>
public static class Trampoline
{
    /// <summary>The end of the computation, with its result.</summary>
    [Pure]
    public static Trampoline<T> Done<T>(T value)
        where T : notnull
        => Trampoline<T>.CreateDone(value ?? throw new ArgumentNullException(nameof(value)));

    /// <summary>The next step of the computation, as a function that is called only when the trampoline runs. Return it instead of
    /// calling the recursive function directly: <c>Trampoline.Call(() => Sum(values, index + 1, accumulator + values[index]))</c>.</summary>
    [Pure]
    public static Trampoline<T> Call<T>(Func<Trampoline<T>> next)
        where T : notnull
        => Trampoline<T>.CreateCall(ArgumentValidator.NotNull(next));
}
