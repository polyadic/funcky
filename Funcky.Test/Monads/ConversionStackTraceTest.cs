using System.Runtime.CompilerServices;

namespace Funcky.Test.Monads;

/// <summary>The conversions to <see cref="Result{TValidResult}"/> set the stack trace of an exception that was never thrown,
/// like <see cref="Result{TValidResult}.Error"/>; it has to start in the method that converts, not inside Funcky.</summary>
public sealed class ConversionStackTraceTest
{
    [Fact]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void OptionToResultStartsTheStackTraceInTheCaller()
    {
        var exception = new InvalidOperationException();

        _ = Option<int>.None.ToResult(exception);

        AssertCallerIsFirst(nameof(OptionToResultStartsTheStackTraceInTheCaller), exception);
    }

    [Fact]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void OptionToResultWithAFactoryStartsTheStackTraceInTheCaller()
    {
        var exception = Assert.Error(Option<int>.None.ToResult(() => new InvalidOperationException()));

        AssertCallerIsFirst(nameof(OptionToResultWithAFactoryStartsTheStackTraceInTheCaller), exception);
    }

    [Fact]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void EitherToResultStartsTheStackTraceInTheCaller()
    {
        var exception = new InvalidOperationException();

        _ = Either<InvalidOperationException, int>.Left(exception).ToResult();

        AssertCallerIsFirst(nameof(EitherToResultStartsTheStackTraceInTheCaller), exception);
    }

    private static void AssertCallerIsFirst(string caller, Exception exception)
    {
        Assert.NotNull(exception.StackTrace);

        var firstLine = exception.StackTrace.Split([Environment.NewLine], StringSplitOptions.None).First();
        Assert.Contains($"{nameof(ConversionStackTraceTest)}.{caller}", firstLine);
    }
}
