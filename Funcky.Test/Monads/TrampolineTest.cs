using FsCheck;
using Funcky.FsCheck;
using Funcky.Test.TestUtilities;
using Xunit.Sdk;

namespace Funcky.Test.Monads;

public sealed class TrampolineTest
{
    // Deep enough to overflow the stack of a plain recursive call (1 MB on the main thread, less on others).
    private const int Depth = 1_000_000;

    [Fact]
    public void ATailRecursiveFunctionRunsOneMillionLevelsDeep()
    {
        var values = Enumerable.Range(1, Depth).Select(value => (long)value).ToArray();

        Assert.Equal(values.Sum(), Sum(values, 0, 0).Run());

        static Trampoline<long> Sum(IReadOnlyList<long> values, int index, long accumulator)
            => index == values.Count
                ? Trampoline.Done(accumulator)
                : Trampoline.Call(() => Sum(values, index + 1, accumulator + values[index]));
    }

    [Fact]
    public void ARecursionThatIsNotATailCallRunsOneMillionLevelsDeep()
    {
        Assert.Equal(Depth, Count(Depth).Run());

        // The addition happens after the recursive call returns, so this is not a tail call.
        static Trampoline<int> Count(int remaining)
            => remaining == 0
                ? Trampoline.Done(0)
                : Trampoline.Call(() => Count(remaining - 1)).Select(count => count + 1);
    }

    [Fact]
    public void ALongChainOfBindsBuiltInALoopRuns()
    {
        var trampoline = Trampoline.Done(0);
        for (var index = 0; index < Depth; index++)
        {
            trampoline = trampoline.SelectMany(value => Trampoline.Done(value + 1));
        }

        Assert.Equal(Depth, trampoline.Run());
    }

    [Fact]
    public void MutualRecursionRunsOneMillionLevelsDeep()
    {
        Assert.True(IsEven(Depth).Run());
        Assert.False(IsEven(Depth + 1).Run());

        static Trampoline<bool> IsEven(int number)
            => number == 0 ? Trampoline.Done(true) : Trampoline.Call(() => IsOdd(number - 1));

        static Trampoline<bool> IsOdd(int number)
            => number == 0 ? Trampoline.Done(false) : Trampoline.Call(() => IsEven(number - 1));
    }

    [Fact]
    public void QuerySyntaxExpressesTreeRecursion()
    {
        Assert.Equal(6765, Fibonacci(20).Run());

        static Trampoline<int> Fibonacci(int n)
            => n < 2
                ? Trampoline.Done(n)
                : from previous in Trampoline.Call(() => Fibonacci(n - 1))
                  from beforePrevious in Trampoline.Call(() => Fibonacci(n - 2))
                  select previous + beforePrevious;
    }

    [Fact]
    public void NothingRunsBeforeRun()
    {
        var trampoline = Trampoline.Call<int>(() => throw new XunitException("The step ran before Run."))
            .Select(value => value + 1)
            .SelectMany(value => Trampoline.Done(value * 2));

        Assert.NotNull(trampoline);
    }

    [Fact]
    public void EveryRunExecutesTheComputationAgain()
    {
        var calls = 0;
        var trampoline = Trampoline.Call(() => Trampoline.Done(++calls));

        Assert.Equal(1, trampoline.Run());
        Assert.Equal(2, trampoline.Run());
    }

    [Fact]
    public void NullIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Trampoline.Done<string>(null!));
        Assert.Throws<ArgumentNullException>(() => Trampoline.Call<int>(null!));
        Assert.Throws<ArgumentNullException>(() => Trampoline.Done(1).Select<int>(null!));
        Assert.Throws<ArgumentNullException>(() => Trampoline.Done(1).SelectMany<int>(null!));
        Assert.Throws<InvalidOperationException>(() => Trampoline.Call<int>(() => null!).Run());
        Assert.Throws<InvalidOperationException>(() => Trampoline.Call<int>(() => null!).Select(x => x + 1).Run());
        Assert.Throws<InvalidOperationException>(() => Trampoline.Done(1).SelectMany<int>(_ => null!).Select(x => x + 1).Run());
        Assert.Throws<InvalidOperationException>(() => Trampoline.Done(1).SelectMany<int>(_ => null!).SelectMany(Trampoline.Done).Run());
        Assert.Throws<InvalidOperationException>(() => Trampoline.Done(1).SelectMany<int, int>(_ => null!, (a, b) => a + b).Run());
        Assert.Throws<InvalidOperationException>(() => Trampoline.Call(() => Trampoline.Done(1)).SelectMany<int>(_ => null!).Select(x => x + 1).Run());
    }

    [FunckyProperty]
    public Property LeftIdentity(int value, Func<int, int> function)
        => CheckAssert.Equal(
            function(value),
            Trampoline.Done(value).SelectMany(x => Trampoline.Done(function(x))).Run());

    [FunckyProperty]
    public Property RightIdentity(int value)
        => CheckAssert.Equal(value, Trampoline.Call(() => Trampoline.Done(value)).SelectMany(Trampoline.Done).Run());

    [FunckyProperty]
    public Property Associativity(int value, Func<int, int> first, Func<int, int> second)
        => CheckAssert.Equal(
            Trampoline.Done(value).SelectMany(x => Trampoline.Done(first(x))).SelectMany(x => Trampoline.Done(second(x))).Run(),
            Trampoline.Done(value).SelectMany(x => Trampoline.Done(first(x)).SelectMany(y => Trampoline.Done(second(y)))).Run());

    [FunckyProperty]
    public Property SelectIsSelectManyWithDone(int value, Func<int, int> function)
        => CheckAssert.Equal(
            Trampoline.Done(value).Select(function).Run(),
            Trampoline.Done(value).SelectMany(x => Trampoline.Done(function(x))).Run());
}
