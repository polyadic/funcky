#if ASYNC_SUPPORTED
namespace Funcky.Async.Test.Extensions.AsyncEnumerableExtensions;

public sealed class SequenceValidationTest
{
    [Fact]
    public async Task SequenceAsyncCollectsTheErrorsOfAllElements()
    {
        var validations = AsyncSequence.Return(
            Validation<string, int>.Valid(1),
            Validation<string, int>.Invalid("a"),
            Validation<string, int>.Invalid(NonEmpty.Create("b", "c")));

        Assert.Equal(Validation<string, IReadOnlyList<int>>.Invalid(NonEmpty.Create("a", "b", "c")).ToString(), (await validations.SequenceAsync()).ToString());
    }

    [Fact]
    public async Task TraverseAsyncReturnsAllValidValues()
    {
        var result = await AsyncSequence.Return(1, 2, 3).TraverseAsync(number => Validation<string, int>.Valid(number * 2));

        Assert.Equal([2, 4, 6], result.GetOrElse([]));
    }
}
#endif
