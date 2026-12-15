using Xunit.Sdk;

namespace Funcky.Xunit.Test.AssertClass;

public sealed class InvalidTest
{
    [Fact]
    public void DoesNotThrowForMatchingErrors()
        => Assert.Invalid(["too large", "not even"], Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even")));

    [Fact]
    public void ReturnsTheErrors()
        => Assert.Equal(["too large", "not even"], Assert.Invalid(Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even"))));

    [Fact]
    public void ThrowsForErrorsInAnotherOrder()
    {
        const string expectedMessage =
            """
            Assert.Invalid() Failure: Values differ
            Expected: Invalid("not even", "too large")
            Actual:   Invalid("too large", "not even")
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Invalid(["not even", "too large"], Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even"))));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }

    [Fact]
    public void ThrowsForMissingErrors()
    {
        const string expectedMessage =
            """
            Assert.Invalid() Failure: Values differ
            Expected: Invalid("too large", "not even")
            Actual:   Invalid("too large")
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Invalid(["too large", "not even"], Validation<string, int>.Invalid("too large")));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }

    [Fact]
    public void ThrowsForValidWithExpectedErrors()
    {
        const string expectedMessage =
            """
            Assert.Invalid() Failure: Values differ
            Expected: Invalid("too large")
            Actual:   Valid(10)
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Invalid(["too large"], Validation<string, int>.Valid(10)));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }

    [Fact]
    public void ThrowsForValid()
    {
        const string expectedMessage =
            """
            Assert.Invalid() Failure: Values differ
            Expected: Invalid(...)
            Actual:   Valid(10)
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Invalid(Validation<string, int>.Valid(10)));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }
}
