using System.Runtime.CompilerServices;

namespace Funcky.Test.Extensions;

internal sealed class SkipOnMonoFact : FactAttribute
{
    public SkipOnMonoFact([CallerFilePath] string? sourceFilePath = null, [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (IsRunningOnMono())
        {
            Skip = "This test does not work on Mono";
        }
    }

    private static bool IsRunningOnMono() => Type.GetType("Mono.Runtime") is not null;
}
