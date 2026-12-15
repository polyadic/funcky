using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Funcky.SourceGenerator.Test;

public static class TestHelper
{
    private const string TestAssemblyName = "Tests";

    // The generated static extension members need C# 14; the driver and the sources must agree on the language version.
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    /// <summary>
    /// Use verify to snapshot test the source generator output.
    /// </summary>
    public static Task Verify(string source)
        => Verifier.Verify(CreateGeneratorDriver(Return(new SourceFile("Source.cs", source))));

    /// <summary>Snapshot test the generator output for several source files, each with its own path.</summary>
    public static Task Verify(params SourceFile[] sources)
        => Verifier.Verify(CreateGeneratorDriver(sources));

    /// <summary>Snapshot test the output of a generator whose output needs types the test compilation does not have (the generated
    /// code is compiled by the projects that use it instead), so only the generator's own diagnostics are checked.</summary>
    public static Task VerifyWithoutCompiling(IIncrementalGenerator generator, string source)
    {
        var driver = CSharpGeneratorDriver
            .Create(generators: [generator.AsSourceGenerator()], parseOptions: ParseOptions)
            .RunGenerators(ToCompilation(Return(new SourceFile("Source.cs", source))));

        var diagnostics = driver.GetRunResult().Diagnostics;
        return diagnostics.IsEmpty
            ? Verifier.Verify(driver)
            : throw new InvalidOperationException($"The generator reported diagnostics:{Environment.NewLine}{string.Join(Environment.NewLine, diagnostics)}");
    }

    /// <summary>
    /// The GeneratorDriver is used to run our generator against a compilation.
    /// </summary>
    private static GeneratorDriver CreateGeneratorDriver(IEnumerable<SourceFile> sources)
    {
        var driver = CSharpGeneratorDriver
            .Create(generators: [new OrNoneFromTryPatternGenerator().AsSourceGenerator()], parseOptions: ParseOptions)
            .RunGeneratorsAndUpdateCompilation(ToCompilation(sources), out var outputCompilation, out var diagnostics);

        var combinedDiagnostics = diagnostics.Concat(outputCompilation.GetDiagnostics()).ToImmutableArray();
        if (combinedDiagnostics.Any(d => d.Severity >= DiagnosticSeverity.Warning))
        {
            throw new InvalidOperationException($"Compilation has warnings or errors:{Environment.NewLine}{string.Join(Environment.NewLine, combinedDiagnostics)}");
        }

        return driver;
    }

    /// <summary>
    /// Create a Roslyn compilation for the syntax tree.
    /// </summary>
    private static CSharpCompilation ToCompilation(IEnumerable<SourceFile> sources)
        => CSharpCompilation.Create(TestAssemblyName, ToSyntaxTrees(sources), GetDependencyReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    /// <summary>
    /// Create references for assemblies we require.
    /// We could add multiple references if required.
    /// </summary>
    private static IEnumerable<PortableExecutableReference> GetDependencyReferences()
        => Return(
            MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location));

    /// <summary>
    /// Parse the provided string into a C# syntax tree.
    /// </summary>
    private static IEnumerable<SyntaxTree> ToSyntaxTrees(IEnumerable<SourceFile> sources)
        => sources.Select(source => CSharpSyntaxTree.ParseText(source.Content, ParseOptions, path: source.Path));

    private static IEnumerable<TItem> Return<TItem>(params TItem[] items)
        => items;

    public sealed record SourceFile(string Path, string Content);
}
