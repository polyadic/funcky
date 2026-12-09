using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Monads;

/// <summary>Option, Either and Result are unions for the C# compiler: their switch expressions name the cases and are exhaustive
/// without a discard. A missing case would be CS8509, which the build treats as an error.</summary>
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
                int value => $"Some({value})",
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
                string left => $"Left({left})",
                int right => $"Right({right})",
            };
    }

    [Fact]
    public void ResultSwitchesOverValueAndException()
    {
        Assert.Equal("Ok(5)", Describe(Result.Ok(5)));
        Assert.Equal("Error(boom)", Describe(Result<int>.Error(new InvalidOperationException("boom"))));

        static string Describe(Result<int> result)
            => result switch
            {
                int value => $"Ok({value})",
                Exception error => $"Error({error.Message})",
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
                T value => $"Some({value})",
                None => "None",
            };

        static string DescribeEither<TLeft, TRight>(Either<TLeft, TRight> either)
            where TLeft : notnull
            where TRight : notnull
            => either switch
            {
                TLeft left => $"Left({left})",
                TRight right => $"Right({right})",
            };
    }

#if NETCOREAPP
    [Fact]
    public void MatchingInGenericCodeDoesNotAllocate()
    {
        var some = Option.Some(42);
        var right = Either<string, int>.Right(42);
        _ = CountSome(some) + CountRight(right);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var count = 0;
        for (var i = 0; i < 1000; i++)
        {
            count += CountSome(some) + CountRight(right);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(2000, count);

        static int CountSome<T>(Option<T> option)
            where T : notnull
            => option is T ? 1 : 0;

        static int CountRight<TLeft, TRight>(Either<TLeft, TRight> either)
            where TLeft : notnull
            where TRight : notnull
            => either is TRight ? 1 : 0;
    }
#endif

    [Fact]
    public void CasesConvertToTheUnion()
    {
        Option<int> none = default(None);
        Either<string, int> left = "oops";
        Either<string, int> right = 5;
        Result<int> error = new InvalidOperationException("boom");

        Assert.None(none);
        Assert.Left("oops", left);
        Assert.Right(5, right);
        Assert.IsType<InvalidOperationException>(Assert.Error(error));
    }

    [Fact]
    public void ConvertingAnExceptionSetsItsStackTraceLikeError()
    {
        var stackTrace = Assert.Error(ConvertedException()).StackTrace;

        Assert.NotNull(stackTrace);
        var firstFrame = stackTrace.Split([Environment.NewLine], StringSplitOptions.None).First();
        Assert.Matches(@"^\s+(\w+) Funcky\.Test\.Monads\.UnionTest\.ConvertedException\s*\(\)", firstFrame);
    }

    [Fact]
    public void ConvertingNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => Convert<string, int>(null!));
        Assert.Throws<ArgumentNullException>(() => ConvertError(null!));

        static Either<TLeft, TRight> Convert<TLeft, TRight>(TLeft left)
            where TLeft : notnull
            where TRight : notnull
            => Either<TLeft, TRight>.IUnionMembers.Create(left);

        static Result<int> ConvertError(Exception exception)
            => exception;
    }

    [Fact]
    public void ANestedEmptyOptionIsACaseOfTheOuterOption()
    {
        var nested = Option.Some(Option<int>.None);

        Assert.True(nested is Option<int> inner && inner is None);
        Assert.False(nested is None);
    }

    [Fact]
    public void TheListPatternKeepsWorking()
    {
        Assert.True(Option.Some(42) is [42]);
        Assert.True(Option<int>.None is []);
    }

    [Fact]
    public void WithIdenticalSidesATypePatternTestsTheLeftSide()
    {
        // Documented limitation: both TryGetValue members have the same signature, so the compiler picks the first one.
        Assert.True(Either<int, int>.Left(1) is int);
        Assert.False(Either<int, int>.Right(1) is int);
        Assert.Equal("right", Either<int, int>.Right(1).Match(left: _ => "left", right: _ => "right"));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void ADefaultEitherIsInNoCase()
    {
        var either = default(Either<string, int>);

        var description = either switch
        {
            string => "left",
            int => "right",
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
    [SuppressMessage("ReSharper", "ConvertTypeCheckPatternToNullCheck", Justification = "The patterns are what is tested.")]
    public void PatternsThatOnlyTestForACaseMatchNone()
    {
        Option<object> none = default;

        Assert.True(none is object);
        Assert.True(none is { });
        Assert.True(none is not null);
        Assert.False(none is [_]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result<int> ConvertedException()
        => new InvalidOperationException("boom");
}
