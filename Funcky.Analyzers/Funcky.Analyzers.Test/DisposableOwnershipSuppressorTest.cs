#pragma warning disable SA1010 // StyleCop support for collection expressions is missing
using System.Collections.Immutable;
using System.Reflection;
using Funcky.BuiltinAnalyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Funcky.Analyzers.Test;

/// <summary>Runs the real CA2000 and IDisposableAnalyzers next to the suppressor, against the real Funcky assembly: the analyzers only
/// report these false positives because Funcky is a compiled reference they cannot look into (#1058). Every case first checks that
/// the analyzer reports at all, so a test cannot pass because a newer analyzer version stopped reporting.</summary>
public sealed class DisposableOwnershipSuppressorTest
{
    private static readonly ImmutableArray<DiagnosticAnalyzer> DisposalAnalyzers = LoadDisposalAnalyzers(
        "IDisposableAnalyzers.dll",
        "Microsoft.CodeAnalysis.NetAnalyzers.dll",
        "Microsoft.CodeAnalysis.CSharp.NetAnalyzers.dll");

    [Theory]
    [InlineData("IDISP004", "public static Either<string, FileStream> M(string path) => Either<string, FileStream>.Right(File.OpenRead(path));")]
    [InlineData("CA2000", "public static Either<string, FileStream> M(string path) => Either<string, FileStream>.Right(File.OpenRead(path));")]
    [InlineData("IDISP004", "public static Either<FileStream, int> M(string path) => Either<FileStream, int>.Left(File.OpenRead(path));")]
    [InlineData("IDISP004", "public static Option<FileStream> M(string path) => Option.Some(File.OpenRead(path));")]
    [InlineData("CA2000", "public static Option<FileStream> M(string path) => Option.Return(File.OpenRead(path));")]
    [InlineData("IDISP004", "public static Result<FileStream> M(string path) => Result.Ok(File.OpenRead(path));")]
    [InlineData("IDISP004", "public static Option<Stream> M(string path) => Option.Some<Stream>(File.OpenRead(path));")]
    [InlineData("CA2000", "public static Validation<string, FileStream> M(string path) => Validation.Valid(File.OpenRead(path));")]
    [InlineData("IDISP005", "public static Option<FileStream> M(string path) => File.OpenRead(path);")]
    [InlineData("IDISP005", "public static Either<string, FileStream> M(string path) { var stream = File.OpenRead(path); return stream; }")]
    [InlineData("IDISP005", "public static async Task<Option<FileStream>> M(string path) { await Task.Yield(); return File.OpenRead(path); }")]
    [InlineData("IDISP001", "public static void M(string path) { Option<FileStream> option = File.OpenRead(path); option.Switch(none: () => { }, some: stream => stream.Dispose()); }")]
    [InlineData("IDISP007", "public static long M(Option<FileStream> option) => option.Match(none: () => 0L, some: stream => { using (stream) { return stream.Length; } });")]
    [InlineData("IDISP007", "public static void M(Result<FileStream> result) => result.Switch(error: _ => { }, ok: stream => { using var owned = stream; owned.ReadByte(); });")]
    [InlineData("IDISP004", "public static Validation<FileStream, int> M(string path) => Validation.Invalid(File.OpenRead(path));")]
    [InlineData("IDISP001", "public static void M(string path) { Option<FileStream> option; option = File.OpenRead(path); option.Switch(none: () => { }, some: stream => stream.Dispose()); }")]
    public async Task SuppressesTheDiagnosticWhenADisposableIsHandedToOrTakenOutOfAMonad(string diagnosticId, string member)
    {
        var diagnostics = await GetDiagnosticsAsync(member, diagnosticId);

        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, diagnostic => Assert.True(diagnostic.IsSuppressed, $"{diagnostic} is not suppressed"));
    }

    [Theory]
    [InlineData("IDISP001", "public static long M(string path) { var stream = File.OpenRead(path); return stream.Length; }")]
    [InlineData("IDISP007", "public static long M(FileStream injected) { using (injected) { return injected.Length; } }")]
    [InlineData("IDISP004", "public static Option<long> M(Option<string> path) => path.Select(p => File.OpenRead(p).Length);")]
    [InlineData("IDISP004", "public static Option<int> M(string path) => Option.Some(File.OpenRead(path).ReadByte());")]
    [InlineData("CA2000", "public static Option<int> M(string path) => Option.Some(File.OpenRead(path).ReadByte());")]
    [InlineData("CA2000", "public static Box<FileStream> M(string path) => Box<FileStream>.Wrap(File.OpenRead(path));")]
    [InlineData("IDISP007", "public static long M(Box<FileStream> box) => box.Match(stream => { using (stream) { return stream.Length; } });")]
    [InlineData("IDISP001", "public static void M() { Option<int> option = new ConvertsToNone(); }")]
    [InlineData("IDISP004", "public static Option<int> M() => Option.Some<int>(new ConvertsToNumber());")]
    [InlineData("IDISP004", "public static Option<byte> M(string path) => File.OpenRead(path).ReadByteOrNone();")]
    [InlineData("IDISP004", "public static Either<FileStream, int> M(string path) => Option.Some(1).ToEither(File.OpenRead(path));")]
    [InlineData("IDISP007", "public static Action<FileStream> M(Option<int> option) => option.Match<Action<FileStream>>(none: stream => { using (stream) { } }, some: _ => _ => { });")]
    public async Task KeepsTheDiagnosticOutsideTheseOwnershipTransfers(string diagnosticId, string member)
    {
        var diagnostics = await GetDiagnosticsAsync(member, diagnosticId);

        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, diagnostic => Assert.False(diagnostic.IsSuppressed, $"{diagnostic} is suppressed"));
    }

    private static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(string member, string diagnosticId)
    {
        var source =
            $$"""
              using System;
              using System.IO;
              using System.Threading.Tasks;
              using Funcky.Extensions;
              using Funcky.Monads;

              public static class Test
              {
                  {{member}}
              }

              public sealed class ConvertsToNone : IDisposable
              {
                  public void Dispose() { }

                  public static implicit operator Option<int>(ConvertsToNone value) => Option<int>.None;
              }

              public sealed class ConvertsToNumber : IDisposable
              {
                  public void Dispose() { }

                  public static implicit operator int(ConvertsToNumber value) => 0;
              }

              public readonly struct Box<T>(T value)
              {
                  public T Value { get; } = value;

                  public static Box<T> Wrap(T value) => new(value);

                  public TResult Match<TResult>(Func<T, TResult> some) => some(Value);
              }
              """;

        var compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
                .WithSpecificDiagnosticOptions([new("CA2000", ReportDiagnostic.Warn)]));

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var options = new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true);
        var diagnostics = await compilation
            .WithAnalyzers([.. DisposalAnalyzers, new DisposableOwnershipSuppressor()], options)
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics.Where(diagnostic => diagnostic.Id == "AD0001"));

        return [.. diagnostics.Where(diagnostic => diagnostic.Id == diagnosticId)];
    }

    private static IEnumerable<MetadataReference> GetReferences()
        => ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name is "mscorlib.dll" or "netstandard.dll"))
            .Append(typeof(Funcky.Monads.Option<>).Assembly.Location)
            .Select(path => MetadataReference.CreateFromFile(path));

    /// <summary>Only the analyzers that report CA2000 or an IDISP rule: NetAnalyzers alone has hundreds.</summary>
    private static ImmutableArray<DiagnosticAnalyzer> LoadDisposalAnalyzers(params string[] fileNames)
        => fileNames
            .Select(fileName => Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, "ThirdPartyAnalyzers", fileName)))
            .SelectMany(GetLoadableTypes)
            .Where(type => type is { IsAbstract: false } && typeof(DiagnosticAnalyzer).IsAssignableFrom(type)
                && type.GetCustomAttribute<DiagnosticAnalyzerAttribute>() is { } attribute && attribute.Languages.Contains(LanguageNames.CSharp))
            .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type, nonPublic: true)!)
            .Where(analyzer => analyzer.SupportedDiagnostics.Any(descriptor => descriptor.Id == "CA2000" || descriptor.Id.StartsWith("IDISP", StringComparison.Ordinal)))
            .ToImmutableArray();

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
