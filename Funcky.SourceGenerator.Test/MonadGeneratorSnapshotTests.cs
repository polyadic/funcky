namespace Funcky.SourceGenerator.Test;

public sealed class MonadGeneratorSnapshotTests
{
    [Fact]
    public Task GeneratesTheBindsAndZipIntoTheClassesTheCompilationDeclares()
        => TestHelper.VerifyWithoutCompiling(
            new MonadGenerator(),
            """
            namespace Funcky.Monads
            {
                public static partial class OptionAsyncExtensions { }
                public static partial class ResultAsyncExtensions { }
                public static partial class EitherAsyncExtensions { }
                public static partial class Validation { }
            }
            """);

    // Funcky below .NET 10 and the type-forward assets of Funcky.Async do not declare the async extension classes.
    [Fact]
    public Task GeneratesNothingWithoutTheTargetClasses()
        => TestHelper.VerifyWithoutCompiling(
            new MonadGenerator(),
            """
            namespace Funcky.Monads
            {
                public static class Unrelated { }
            }
            """);

    [Fact]
    public Task GeneratesOnlyIntoTheDeclaredClasses()
        => TestHelper.VerifyWithoutCompiling(
            new MonadGenerator(),
            """
            namespace Funcky.Monads
            {
                public static partial class OptionAsyncExtensions { }
            }
            """);
}
