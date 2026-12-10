#if ASYNC_SUPPORTED
using FsCheck.Xunit;

namespace Funcky.Async.Test;

// FsCheck's PropertyAttribute has no constructor that takes the source information, so there is nothing to forward it to.
#pragma warning disable xUnit3003
internal sealed class FunckyAsyncPropertyAttribute : PropertyAttribute
#pragma warning restore xUnit3003
{
    public FunckyAsyncPropertyAttribute()
    {
        Arbitrary = [typeof(AsyncGenerator)];
    }
}
#endif
