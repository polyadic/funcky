#if ASYNC_SUPPORTED
using Funcky.Async.Test.TestUtilities;

namespace Funcky.Async.Test.Extensions.AsyncEnumerableExtensions;

public sealed class ToNonEmptyOrNoneTest
{
    [Fact]
    public async Task ToNonEmptyOrNoneAsyncReturnsNoneForAnEmptySequence()
        => Assert.None(await AsyncEnumerable.Empty<int>().ToNonEmptyOrNoneAsync());

    [Fact]
    public async Task ToNonEmptyOrNoneAsyncCopiesANonEmptySequence()
        => Assert.Some(NonEmpty.Create(3, 1, 4), await AsyncSequence.Return(3, 1, 4).ToNonEmptyOrNoneAsync());

    [Fact]
    public async Task ToNonEmptyOrNoneAsyncPassesTheCancellationTokenToTheSequence()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        Assert.None(await new AssertIsCancellationRequestedAsyncSequence<int>().ToNonEmptyOrNoneAsync(cancellationTokenSource.Token));
    }
}
#endif
