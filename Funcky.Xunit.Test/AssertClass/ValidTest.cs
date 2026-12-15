using Xunit.Sdk;

namespace Funcky.Xunit.Test.AssertClass;

public sealed class ValidTest
{
    [Fact]
    public void DoesNotThrowForMatchingValid()
        => Assert.Valid(10, Validation<string, int>.Valid(10));

    [Fact]
    public void ReturnsTheValidValue()
    {
        var value = Assert.Valid(Validation<string, int>.Valid(10));
        Assert.Equal(10, value);
    }

    [Fact]
    public void ThrowsForMismatchingValid()
    {
        const string expectedMessage =
            """
            Assert.Valid() Failure: Values differ
            Expected: Valid(10)
            Actual:   Valid(11)
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Valid(10, Validation<string, int>.Valid(11)));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }

    [Fact]
    public void ThrowsForInvalidWithExpectedValueAndListsTheErrors()
    {
        const string expectedMessage =
            """
            Assert.Valid() Failure: Values differ
            Expected: Valid(10)
            Actual:   Invalid("too large", "not even")
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Valid(10, Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even"))));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }

    [Fact]
    public void ThrowsForInvalid()
    {
        const string expectedMessage =
            """
            Assert.Valid() Failure: Values differ
            Expected: Valid(...)
            Actual:   Invalid("too large")
            """;
        var exception = Assert.ThrowsAny<XunitException>(() => Assert.Valid(Validation<string, int>.Invalid("too large")));
        Assert.Equal(expectedMessage.ReplaceLineEndings(Environment.NewLine), exception.Message);
    }
}
