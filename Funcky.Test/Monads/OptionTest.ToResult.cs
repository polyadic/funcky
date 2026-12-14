using Xunit.Sdk;

namespace Funcky.Test.Monads;

public sealed partial class OptionTest
{
    [Fact]
    public void ToResultReturnsOkWhenOptionIsSome()
    {
        Assert.Ok(42, Option.Some(42).ToResult(new InvalidOperationException()));
    }

    [Fact]
    public void ToResultReturnsTheGivenErrorWhenOptionIsNone()
    {
        var exception = new InvalidOperationException();
        Assert.Same(exception, Assert.Error(Option<int>.None.ToResult(exception)));
    }

    [Fact]
    public void ToResultWithAFactoryReturnsOkWithoutCallingTheFactoryWhenOptionIsSome()
    {
        Assert.Ok(42, Option.Some(42).ToResult(() => throw new XunitException("The error factory was unexpectedly called")));
    }

    [Fact]
    public void ToResultWithAFactoryReturnsTheCreatedErrorWhenOptionIsNone()
    {
        var error = Assert.Error(Option<int>.None.ToResult(() => new InvalidOperationException("created")));
        Assert.Equal("created", error.Message);
    }

    [Fact]
    public void ToResultSetsTheStackTraceOfAnUnthrownException()
    {
        var exception = new InvalidOperationException();

        _ = Option<int>.None.ToResult(exception);

        Assert.Contains(nameof(ToResultSetsTheStackTraceOfAnUnthrownException), exception.StackTrace);
    }
}
