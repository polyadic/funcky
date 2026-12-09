#if NETCOREAPP
namespace Funcky.Test.Monads;

/// <summary>Select and SelectMany of the struct monads allocate nothing themselves; the selectors here are static lambdas, which the compiler caches.</summary>
/// <remarks>The tests only run in a Release build, as CI does: in a Debug build the unoptimized code allocates.</remarks>
public sealed class MonadAllocationTest
{
    private const int Iterations = 1000;

    [ReleaseOnlyFact]
    public void OptionSelectAndSelectManyDoNotAllocate()
        => AssertNoAllocation(static () =>
        {
            var some = Option.Some(1);
            var none = Option<int>.None;
            _ = some.Select(static x => x + 1);
            _ = none.Select(static x => x + 1);
            _ = some.SelectMany(static x => Option.Some(x + 1));
            _ = some.SelectMany(static x => Option.Some(x + 1), static (x, y) => x + y);
            _ = some.SelectMany(static _ => Option<int>.None, static (x, y) => x + y);
        });

    [ReleaseOnlyFact]
    public void EitherSelectAndSelectManyDoNotAllocate()
        => AssertNoAllocation(static () =>
        {
            var right = Either<int, int>.Right(1);
            var left = Either<int, int>.Left(1);
            _ = right.Select(static x => x + 1);
            _ = left.Select(static x => x + 1);
            _ = right.SelectMany(static x => Either<int, int>.Right(x + 1));
            _ = right.SelectMany(static x => Either<int, int>.Right(x + 1), static (x, y) => x + y);
            _ = right.SelectMany(static x => Either<int, int>.Left(x), static (x, y) => x + y);
        });

    [ReleaseOnlyFact]
    public void ResultSelectAndSelectManyDoNotAllocate()
    {
        // The error result is created once, outside the measured loop: creating one captures a stack trace.
        var error = Result<int>.Error(new InvalidOperationException("boom"));
        AssertNoAllocation(() =>
        {
            var ok = Result.Ok(1);
            _ = ok.Select(static x => x + 1);
            _ = error.Select(static x => x + 1);
            _ = ok.SelectMany(static x => Result.Ok(x + 1));
            _ = ok.SelectMany(static x => Result.Ok(x + 1), static (x, y) => x + y);
            _ = error.SelectMany(static x => Result.Ok(x + 1), static (x, y) => x + y);
        });
    }

    [ReleaseOnlyFact]
    public void QueryExpressionsOverOptionsDoNotAllocate()
        => AssertNoAllocation(static () =>
        {
            _ = from x in Option.Some(1)
                from y in Option.Some(2)
                select x + y;
        });

    [ReleaseOnlyFact]
    public void DownCastBetweenReferenceTypesDoesNotAllocate()
    {
        // The values are created once, outside the measured loop.
        object text = "hello world";
        var option = Option.Some(text);
        var result = Result.Ok(text);
        var either = Either<int, object>.Right(text);
        AssertNoAllocation(() =>
        {
            _ = option.DownCast<string>();
            _ = option.DownCast<Uri>();
            _ = result.DownCast<string>();
            _ = either.DownCast<string>(failedCast: static () => 0);
            _ = either.DownCast<Uri>(failedCast: static () => 0);
        });
    }

    private static void AssertNoAllocation(Action action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Iterations; i++)
        {
            action();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
#endif
