using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Monads;

/// <summary>Option, Either and Result are unions of wrapper case types for the C# compiler: their switch expressions name the
/// cases and are exhaustive without a discard. A missing case would be CS8509, which the build treats as an error.</summary>
public sealed class UnionTest
{
    [Fact]
    public void OptionSwitchesOverItsCases()
    {
        Assert.Equal("Some(42)", Describe(Option.Some(42)));
        Assert.Equal("None", Describe(Option<int>.None));
        Assert.Equal("None", Describe(default));

        static string Describe(Option<int> option)
            => option switch
            {
                Some<int>(var value) => $"Some({value})",
                None => "None",
            };
    }

    [Fact]
    public void EitherSwitchesOverItsSides()
    {
        Assert.Equal("Left(oops)", Describe(Either<string, int>.Left("oops")));
        Assert.Equal("Right(5)", Describe(Either<string, int>.Right(5)));

        static string Describe(Either<string, int> either)
            => either switch
            {
                Left<string>(var left) => $"Left({left})",
                Right<int>(var right) => $"Right({right})",
            };
    }

    [Fact]
    public void ResultSwitchesOverItsCases()
    {
        Assert.Equal("Ok(5)", Describe(Result.Ok(5)));
        Assert.Equal("Error(boom)", Describe(Result<int>.Error(new InvalidOperationException("boom"))));

        static string Describe(Result<int> result)
            => result switch
            {
                Ok<int>(var value) => $"Ok({value})",
                Error(var error) => $"Error({error.Message})",
            };
    }

    [Fact]
    public void TheExceptionOfAnErrorCanBeMatchedByType()
    {
        Assert.Equal("timeout", Describe(Result<int>.Error(new TimeoutException())));
        Assert.Equal("other", Describe(Result<int>.Error(new InvalidOperationException())));
        Assert.Equal("ok", Describe(Result.Ok(1)));

        static string Describe(Result<int> result)
            => result switch
            {
                Ok<int> => "ok",
                Error(TimeoutException) => "timeout",
                Error => "other",
            };
    }

    [Fact]
    public void CasesMatchInCodeThatIsGenericOverThePayload()
    {
        Assert.Equal("Some(x)", Describe(Option.Some("x")));
        Assert.Equal("None", Describe(Option<string>.None));
        Assert.Equal("Right(5)", DescribeEither(Either<string, int>.Right(5)));

        static string Describe<T>(Option<T> option)
            where T : notnull
            => option switch
            {
                Some<T>(var value) => $"Some({value})",
                None => "None",
            };

        static string DescribeEither<TLeft, TRight>(Either<TLeft, TRight> either)
            where TLeft : notnull
            where TRight : notnull
            => either switch
            {
                Left<TLeft>(var left) => $"Left({left})",
                Right<TRight>(var right) => $"Right({right})",
            };
    }

#if NETCOREAPP
    [ReleaseOnlyFact]
    public void MatchingInGenericCodeDoesNotAllocate()
    {
        var some = Option.Some(42);
        var right = Either<string, int>.Right(42);
        var ok = Result.Ok(42);
        _ = CountSome(some) + CountRight(right) + CountOk(ok);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var count = 0;
        for (var i = 0; i < 1000; i++)
        {
            count += CountSome(some) + CountRight(right) + CountOk(ok);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(3000, count);

        static int CountSome<T>(Option<T> option)
            where T : notnull
            => option is Some<T>(_) ? 1 : 0;

        static int CountRight<TLeft, TRight>(Either<TLeft, TRight> either)
            where TLeft : notnull
            where TRight : notnull
            => either is Right<TRight>(_) ? 1 : 0;

        static int CountOk<T>(Result<T> result)
            where T : notnull
            => result is Ok<T>(_) ? 1 : 0;
    }
#endif

    [Fact]
    public void CasesConvertToTheUnion()
    {
        Option<int> some = new Some<int>(5);
        Option<int> none = Option.None;
        Either<string, int> left = Either.Left("oops");
        Either<string, int> right = Either.Right(5);
        Result<int> ok = new Ok<int>(5);
        Result<int> error = Result.Error(new InvalidOperationException("boom"));

        Assert.Some(5, some);
        Assert.None(none);
        Assert.Left("oops", left);
        Assert.Right(5, right);
        Assert.Ok(5, ok);
        Assert.IsType<InvalidOperationException>(Assert.Error(error));
    }

    [Fact]
    public void TheNonGenericConstructorsTakeTheMissingTypeFromTheTarget()
    {
        Assert.Left("not found", Find(found: false));
        Assert.Right(42, Find(found: true));
        Assert.IsType<FileNotFoundException>(Assert.Error(Load(exists: false)));

        static Either<string, int> Find(bool found)
            => found ? Either.Right(42) : Either.Left("not found");

        static Result<string> Load(bool exists)
            => exists ? Result.Ok("content") : Result.Error(new FileNotFoundException());
    }

    [Fact]
    public void ConvertingAnErrorSetsTheStackTraceOfItsExceptionLikeResultError()
    {
        var stackTrace = Assert.Error(ConvertedError()).StackTrace;

        Assert.NotNull(stackTrace);
        var firstFrame = stackTrace.Split([Environment.NewLine], StringSplitOptions.None).First();
        Assert.Matches(@"^\s+(\w+) Funcky\.Test\.Monads\.UnionTest\.ConvertedError\s*\(\)", firstFrame);
    }

    [Fact]
    public void CasesRejectNull()
    {
#pragma warning disable λ0005 // The test asserts the exception.
        Assert.Throws<ArgumentNullException>(() => new Some<string>(null!));
        Assert.Throws<ArgumentNullException>(() => Either.Left<string>(null!));
        Assert.Throws<ArgumentNullException>(() => Either.Right<string>(null!));
        Assert.Throws<ArgumentNullException>(() => new Ok<string>(null!));
        Assert.Throws<ArgumentNullException>(() => Result.Error(null!));
#pragma warning restore λ0005
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally converting an invalid case.")]
    public void ConvertingADefaultCaseThrows()
    {
        Assert.Throws<ArgumentNullException>(() => ConvertSome(default));
        Assert.Throws<ArgumentNullException>(() => ConvertLeft(default));
        Assert.Throws<ArgumentNullException>(() => ConvertError(default));

        static Option<string> ConvertSome(Some<string> some) => some;

        static Either<string, int> ConvertLeft(Left<string> left) => left;

        static Result<int> ConvertError(Error error) => error;
    }

    [Fact]
    public void ANestedEmptyOptionIsACaseOfTheOuterOption()
    {
        var nested = Option.Some(Option<int>.None);

        Assert.True(nested is Some<Option<int>>(None));
        Assert.False(nested is None);
    }

    [Fact]
    public void TheListPatternKeepsWorking()
    {
        Assert.True(Option.Some(42) is [42]);
        Assert.True(Option<int>.None is []);
    }

    [Fact]
    public void SidesOfTheSameTypeAreDistinctCases()
    {
        Assert.Equal("left 1", Describe(Either<int, int>.Left(1)));
        Assert.Equal("right 2", Describe(Either<int, int>.Right(2)));
        Assert.False(Either<int, int>.Right(1) is Left<int>);

        static string Describe(Either<int, int> either)
            => either switch
            {
                Left<int>(var left) => $"left {left}",
                Right<int>(var right) => $"right {right}",
            };
    }

    [Fact]
    public void AResultOfAnExceptionTellsItsCasesApart()
    {
        var value = new InvalidOperationException("value");

        Assert.True(Result.Ok<Exception>(value) is Ok<Exception>(var ok) && ok == value);
        Assert.True(Result<Exception>.Error(new TimeoutException()) is Error(TimeoutException));
        Assert.False(Result.Ok<Exception>(new TimeoutException()) is Error);
    }

    [Fact]
    public void AnOptionOfObjectDoesNotMatchNoneAsSome()
    {
        Assert.Equal("none", Describe(Option<object>.None));
        Assert.Equal("some 1", Describe(Option.Some<object>(1)));

        static string Describe(Option<object> option)
            => option switch
            {
                Some<object>(var item) => $"some {item}",
                None => "none",
            };
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void ADefaultEitherIsInNoCase()
    {
        var either = default(Either<string, int>);

        var description = either switch
        {
            Left<string> => "left",
            Right<int> => "right",
            _ => "uninitialized",
        };

        Assert.Equal("uninitialized", description);
    }

    [Fact]
    public void NoneIsAValueWithoutState()
    {
        Assert.Equal(default, default(None));
        Assert.True(default(None) == default(None));
        Assert.Equal("None", default(None).ToString());
        Assert.Equal(0, default(None).GetHashCode());
    }

    [Fact]
    public void CasesHaveValueEqualityAndTheFormatOfTheirUnion()
    {
        Assert.Equal(new Some<int>(42), new Some<int>(42));
        Assert.True(Either.Left("a") == Either.Left("a"));
        Assert.True(new Ok<int>(1) != new Ok<int>(2));
        Assert.Equal(new Some<string>("a").GetHashCode(), new Some<string>("a").GetHashCode());

        var exception = new InvalidOperationException("boom");
        Assert.Equal(Result.Error(exception), Result.Error(exception));

        Assert.Equal(Option.Some(42).ToString(), new Some<int>(42).ToString());
        Assert.Equal(Either<string, int>.Left("a").ToString(), Either.Left("a").ToString());
        Assert.Equal(Either<string, int>.Right(1).ToString(), Either.Right(1).ToString());
        Assert.Equal(Result.Ok(1).ToString(), new Ok<int>(1).ToString());
        Assert.Equal(Result<int>.Error(exception).ToString(), Result.Error(exception).ToString());
    }

    [Fact]
    [SuppressMessage("ReSharper", "ConvertTypeCheckPatternToNullCheck", Justification = "The patterns are what is tested.")]
    public void PatternsThatOnlyTestForACaseMatchNone()
    {
        Option<object> none = default;

        Assert.True(none is object);
        Assert.True(none is { });
        Assert.True(none is not null);
        Assert.False(none is [_]);
        Assert.False(none is Some<object>);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> ConvertedError()
        => Result.Error(new InvalidOperationException("boom"));
}
