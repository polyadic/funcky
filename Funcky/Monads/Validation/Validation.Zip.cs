using Funcky.Internal.Validators;

namespace Funcky.Monads;

// Hand-written arities until the monad generator (#1036) produces them.
public static partial class Validation
{
    /// <summary>Combines 2 independent validations and projects their valid values. The result is valid when both are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Func<T1, T2, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where TResult : notnull
        => validation1.Zip(validation2, ArgumentValidator.NotNull(resultSelector));

    /// <summary>Combines 3 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Func<T1, T2, T3, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, (p, t3) => resultSelector(p.t1, p.t2, t3));
    }

    /// <summary>Combines 4 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, T4, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Validation<TError, T4> validation4, Func<T1, T2, T3, T4, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, static (p, t3) => (p.t1, p.t2, t3))
            .Zip(validation4, (p, t4) => resultSelector(p.t1, p.t2, p.t3, t4));
    }

    /// <summary>Combines 5 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, T4, T5, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Validation<TError, T4> validation4, Validation<TError, T5> validation5, Func<T1, T2, T3, T4, T5, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, static (p, t3) => (p.t1, p.t2, t3))
            .Zip(validation4, static (p, t4) => (p.t1, p.t2, p.t3, t4))
            .Zip(validation5, (p, t5) => resultSelector(p.t1, p.t2, p.t3, p.t4, t5));
    }

    /// <summary>Combines 6 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, T4, T5, T6, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Validation<TError, T4> validation4, Validation<TError, T5> validation5, Validation<TError, T6> validation6, Func<T1, T2, T3, T4, T5, T6, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull
        where T6 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, static (p, t3) => (p.t1, p.t2, t3))
            .Zip(validation4, static (p, t4) => (p.t1, p.t2, p.t3, t4))
            .Zip(validation5, static (p, t5) => (p.t1, p.t2, p.t3, p.t4, t5))
            .Zip(validation6, (p, t6) => resultSelector(p.t1, p.t2, p.t3, p.t4, p.t5, t6));
    }

    /// <summary>Combines 7 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, T4, T5, T6, T7, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Validation<TError, T4> validation4, Validation<TError, T5> validation5, Validation<TError, T6> validation6, Validation<TError, T7> validation7, Func<T1, T2, T3, T4, T5, T6, T7, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull
        where T6 : notnull
        where T7 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, static (p, t3) => (p.t1, p.t2, t3))
            .Zip(validation4, static (p, t4) => (p.t1, p.t2, p.t3, t4))
            .Zip(validation5, static (p, t5) => (p.t1, p.t2, p.t3, p.t4, t5))
            .Zip(validation6, static (p, t6) => (p.t1, p.t2, p.t3, p.t4, p.t5, t6))
            .Zip(validation7, (p, t7) => resultSelector(p.t1, p.t2, p.t3, p.t4, p.t5, p.t6, t7));
    }

    /// <summary>Combines 8 independent validations and projects their valid values. The result is valid when all of them are;
    /// otherwise it has the errors of all invalid ones, in the order of the arguments, and <paramref name="resultSelector"/> is not called.</summary>
    [Pure]
    public static Validation<TError, TResult> Zip<TError, T1, T2, T3, T4, T5, T6, T7, T8, TResult>(Validation<TError, T1> validation1, Validation<TError, T2> validation2, Validation<TError, T3> validation3, Validation<TError, T4> validation4, Validation<TError, T5> validation5, Validation<TError, T6> validation6, Validation<TError, T7> validation7, Validation<TError, T8> validation8, Func<T1, T2, T3, T4, T5, T6, T7, T8, TResult> resultSelector)
        where TError : notnull
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull
        where T6 : notnull
        where T7 : notnull
        where T8 : notnull
        where TResult : notnull
    {
        ArgumentValidator.NotNull(resultSelector);

        return validation1
            .Zip(validation2, static (t1, t2) => (t1, t2))
            .Zip(validation3, static (p, t3) => (p.t1, p.t2, t3))
            .Zip(validation4, static (p, t4) => (p.t1, p.t2, p.t3, t4))
            .Zip(validation5, static (p, t5) => (p.t1, p.t2, p.t3, p.t4, t5))
            .Zip(validation6, static (p, t6) => (p.t1, p.t2, p.t3, p.t4, p.t5, t6))
            .Zip(validation7, static (p, t7) => (p.t1, p.t2, p.t3, p.t4, p.t5, p.t6, t7))
            .Zip(validation8, (p, t8) => resultSelector(p.t1, p.t2, p.t3, p.t4, p.t5, p.t6, p.t7, t8));
    }
}
