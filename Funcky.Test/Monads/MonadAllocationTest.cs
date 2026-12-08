#if NETCOREAPP
namespace Funcky.Test.Monads;

/// <summary>Select and SelectMany of the struct monads allocate nothing themselves; the selectors here are static lambdas, which the compiler caches.</summary>
public sealed class MonadAllocationTest
{
    private const int Iterations = 1000;

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
    public void QueryExpressionsOverOptionsDoNotAllocate()
        => AssertNoAllocation(static () =>
        {
            _ = from x in Option.Some(1)
                from y in Option.Some(2)
                select x + y;
        });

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
