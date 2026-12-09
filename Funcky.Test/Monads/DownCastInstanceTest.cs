using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Monads;

/// <summary>The fluent <c>DownCast</c> on <see cref="Option{TItem}"/>, <see cref="Result{TValidResult}"/> and <see cref="Either{TLeft,TRight}"/> (#868).</summary>
public sealed class DownCastInstanceTest
{
    [Fact]
    public void OptionDownCastGivesSomeWhenTheItemHasTheType()
        => Assert.Some("hello world", Option.Some<object>("hello world").DownCast<string>());

    [Fact]
    public void OptionDownCastGivesNoneWhenTheItemHasAnotherType()
        => Assert.None(Option.Some(new object()).DownCast<string>());

    [Fact]
    public void OptionDownCastOfNoneGivesNone()
        => Assert.None(Option<object>.None.DownCast<string>());

    [Fact]
    public void OptionDownCastWorksWithInterfacesAndValueTypes()
    {
        Assert.Some(42, Option.Some<object>(42).DownCast<int>());
        Assert.None(Option.Some<object>(42L).DownCast<int>());
        Assert.Some(42, Option.Some(42).DownCast<IComparable>().Select(comparable => (int)comparable));
        Assert.Some("hello world", Option.Some<IEnumerable<char>>("hello world").DownCast<string>());
    }

    [Fact]
    public void OptionDownCastIgnoresUserDefinedConversions()
        => Assert.None(Option.Some<object>(42).DownCast<Option<int>>());

    [Fact]
    public void OptionDownCastReadsFluentlyInAChain()
    {
        var source = Either<Shape, int>.Left(new Circle(Radius: 2));

        var radius = source
            .LeftOrNone()
            .DownCast<Circle>()
            .Select(circle => circle.Radius)
            .GetOrElse(0);

        Assert.Equal(2, radius);
    }

    [Fact]
    public void ResultDownCastGivesOkWhenTheValueHasTheType()
        => Assert.Ok("hello world", Result.Ok<object>("hello world").DownCast<string>());

    [Fact]
    public void ResultDownCastGivesAnInvalidCastExceptionThatNamesBothTypes()
    {
        var exception = Assert.Error(Result.Ok(new object()).DownCast<string>());

        var invalidCast = Assert.IsType<InvalidCastException>(exception);
        Assert.Equal("Unable to cast object of type 'System.Object' to type 'System.String'.", invalidCast.Message);
    }

    [Fact]
    public void ResultDownCastStartsTheStackTraceInTheCaller()
    {
        var stackTrace = Assert.Error(FailedDownCast()).StackTrace;

        Assert.NotNull(stackTrace);
        var firstFrame = stackTrace.Split([Environment.NewLine], StringSplitOptions.None).First();
        Assert.Matches(@"^\s+(\w+) Funcky\.Test\.Monads\.DownCastInstanceTest\.FailedDownCast\s*\(\)", firstFrame);
    }

    [Fact]
    public void ResultDownCastPassesAnExistingErrorOn()
    {
        var error = new FileNotFoundException();

        Assert.Same(error, Assert.Error(Result<object>.Error(error).DownCast<string>()));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void ResultDownCastOfADefaultResultThrows()
        => Assert.Throws<NotSupportedException>(() => default(Result<object>).DownCast<string>());

    [Fact]
    public void EitherDownCastGivesRightWhenTheValueHasTheType()
        => Assert.Right("hello world", Either<string, object>.Right("hello world").DownCast<string>(failedCast: () => "failed cast"));

    [Fact]
    public void EitherDownCastGivesTheLeftOfFailedCastWhenTheValueHasAnotherType()
        => Assert.Left("failed cast", Either<string, object>.Right(new object()).DownCast<string>(failedCast: () => "failed cast"));

    [Fact]
    public void EitherDownCastPassesAnExistingLeftOnWithoutCallingFailedCast()
        => Assert.Left("initial", Either<string, object>.Left("initial").DownCast<string>(failedCast: () => throw new InvalidOperationException("must not be called")));

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void EitherDownCastOfADefaultEitherThrows()
        => Assert.Throws<NotSupportedException>(() => default(Either<string, object>).DownCast<string>(failedCast: () => "failed cast"));

    [Fact]
    public void AnUpcastIsASelectWithAnExplicitReturnType()
    {
        Option<object> option = Option.Some("hello world").Select(object (text) => text);
        Result<object> result = Result.Ok("hello world").Select(object (text) => text);
        Either<string, object> either = Either<string, string>.Right("hello world").Select(object (text) => text);

        Assert.Some("hello world", option);
        Assert.Ok("hello world", result);
        Assert.Right("hello world", either);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<string> FailedDownCast()
        => Result.Ok(new object()).DownCast<string>();

    private abstract record Shape;

    private sealed record Circle(int Radius) : Shape;
}
