namespace Funcky.Test.Monads;

public sealed partial class ResultTest
{
    [Fact]
    public void OkOrNoneReturnsTheValueWhenResultIsOk()
    {
        Assert.Some(42, Result.Ok(42).OkOrNone());
    }

    [Fact]
    public void OkOrNoneReturnsNoneWhenResultIsError()
    {
        Assert.None(Result<int>.Error(new InvalidOperationException()).OkOrNone());
    }

    [Fact]
    public void ErrorOrNoneReturnsTheExceptionWhenResultIsError()
    {
        var exception = new InvalidOperationException();
        Assert.Same(exception, Assert.Some(Result<int>.Error(exception).ErrorOrNone()));
    }

    [Fact]
    public void ErrorOrNoneReturnsNoneWhenResultIsOk()
    {
        Assert.None(Result.Ok(42).ErrorOrNone());
    }

    [Fact]
    public void ToEitherReturnsRightWhenResultIsOk()
    {
        Assert.Right(42, Result.Ok(42).ToEither());
    }

    [Fact]
    public void ToEitherReturnsTheExceptionAsLeftWhenResultIsError()
    {
        var exception = new InvalidOperationException();
        Assert.Same(exception, Assert.Left(Result<int>.Error(exception).ToEither()));
    }
}
