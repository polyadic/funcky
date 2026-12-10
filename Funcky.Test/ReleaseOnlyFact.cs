using System.Runtime.CompilerServices;

namespace Funcky.Test;

/// <summary>A fact that only runs in an optimized build, for tests that measure what the JIT makes of the code, such as allocations.</summary>
internal sealed class ReleaseOnlyFact : FactAttribute
{
    public ReleaseOnlyFact([CallerFilePath] string? sourceFilePath = null, [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
#if DEBUG
        Skip = "Only meaningful in a Release build: unoptimized code allocates where optimized code does not";
#endif
    }
}
