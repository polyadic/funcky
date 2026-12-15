using Microsoft.CodeAnalysis;
using Xunit;
using VerifyCS = Funcky.Analyzers.Test.CSharpCodeFixVerifier<Funcky.Analyzers.Disposal.DiscardedDisposableMonadAnalyzer, Funcky.Analyzers.Disposal.DisposeDiscardedMonadCodeFix>;

namespace Funcky.Analyzers.Test.Disposal;

/// <summary>The stubs live in a project of their own, like the Funcky package: the rule tells Funcky's methods (wrapping factories,
/// pass-throughs, lookups) from the user's by their assembly.</summary>
public sealed class DiscardedDisposableMonadTest
{
    private const string FunckyProject = "Funcky";

    private const string FunckyStubs = """
        namespace Funcky
        {
            using System.Collections;
            using System.Collections.Generic;

            public sealed class NonEmpty<T> : IEnumerable<T>
            {
                public IEnumerator<T> GetEnumerator() => throw null;
                IEnumerator IEnumerable.GetEnumerator() => throw null;
            }
        }

        namespace Funcky.Monads
        {
            using System;

            public readonly struct Option<TItem>
            {
                public void Switch(Action none, Action<TItem> some) { }
                public Option<TItem> Inspect(Action<TItem> inspector) => this;
                public Option<TItem> Where(Func<TItem, bool> predicate) => this;
            }

            public static class Option
            {
                public static Option<T> Some<T>(T value) => default;
            }

            public readonly struct Result<TValidResult>
            {
                public void Switch(Action<Exception> error, Action<TValidResult> ok) { }
            }

            public static class Result
            {
                public static Result<T> Ok<T>(T value) => default;
            }

            public readonly struct Either<TLeft, TRight>
            {
                public static Either<TLeft, TRight> Left(TLeft left) => default;
                public static Either<TLeft, TRight> Right(TRight right) => default;
                public void Switch(Action<TLeft> left, Action<TRight> right) { }
            }

            public static class Either
            {
                public static Right<T> Right<T>(T value) => default;
            }

            public readonly struct Right<TRight>
            {
                public TRight Value { get; }
            }

            public readonly struct Validation<TError, TValid>
            {
                public static Validation<TError, TValid> Valid(TValid valid) => default;
                public void Switch(Action<NonEmpty<TError>> invalid, Action<TValid> valid) { }
            }
        }

        namespace Funcky.Extensions
        {
            using System.Collections.Generic;
            using Funcky.Monads;

            public static class DictionaryExtensions
            {
                public static Option<TValue> GetValueOrNone<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue> dictionary, TKey key) => default;
            }
        }
        """;

    [Theory]
    [InlineData("_ = Option.Some(new MemoryStream());", "Option.Some(new MemoryStream()).Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("OpenOrNone();", "OpenOrNone().Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("_ = Result.Ok(new MemoryStream());", "Result.Ok(new MemoryStream()).Switch(error: _ => { }, ok: disposable => disposable.Dispose());")]
    [InlineData("_ = Either<string, MemoryStream>.Right(new MemoryStream());", "Either<string, MemoryStream>.Right(new MemoryStream()).Switch(left: _ => { }, right: disposable => disposable.Dispose());")]
    [InlineData("_ = Either<MemoryStream, MemoryStream>.Right(new MemoryStream());", "Either<MemoryStream, MemoryStream>.Right(new MemoryStream()).Switch(left: other => other.Dispose(), right: disposable => disposable.Dispose());")]
    [InlineData("_ = Option.Some(new ExplicitResource());", "Option.Some(new ExplicitResource()).Switch(none: () => { }, some: disposable => ((IDisposable)disposable).Dispose());")]
    [InlineData("_ = Either.Right(new MemoryStream());", "Either.Right(new MemoryStream()).Value.Dispose();")]
    [InlineData("OpenOrNone().Inspect(_ => { });", "OpenOrNone().Inspect(_ => { }).Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("InspectAndOpen();", "InspectAndOpen().Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    public async Task DisposesTheContentOfADiscardedMonad(string statement, string fixedStatement)
        => await VerifyFixAsync(Method($"[|{statement}|]"), Method(fixedStatement));

    [Fact]
    public async Task DisposesEveryErrorOfAValidation()
        => await VerifyFixAsync(
            Method("[|_ = Validation<MemoryStream, MemoryStream>.Valid(new MemoryStream());|]"),
            Method("Validation<MemoryStream, MemoryStream>.Valid(new MemoryStream()).Switch(invalid: errors => { foreach (var error in errors) { error.Dispose(); } }, valid: disposable => disposable.Dispose());"));

    [Fact]
    public async Task ParenthesizesAnAwaitedReceiver()
        => await VerifyFixAsync(
            Method("[|_ = await OpenAsync();|]", isAsync: true),
            Method("(await OpenAsync()).Switch(none: () => { }, some: disposable => disposable.Dispose());", isAsync: true));

    [Fact]
    public async Task ChoosesParameterNamesThatDoNotClashWithTheScope()
        => await VerifyFixAsync(
            Method("int disposable = 1; int _ = 2; [|Result.Ok(new MemoryStream());|]"),
            Method("int disposable = 1; int _ = 2; Result.Ok(new MemoryStream()).Switch(error: __ => { }, ok: disposable2 => disposable2.Dispose());"));

    [Fact]
    public async Task FixesATopLevelStatement()
    {
        var test = CreateTest(
            "using System.IO;\nusing Funcky.Monads;\n\n[|OpenOrNone();|]\n\nstatic Option<MemoryStream> OpenOrNone() => default;\n",
            "using System.IO;\nusing Funcky.Monads;\n\nOpenOrNone().Switch(none: () => { }, some: disposable => disposable.Dispose());\n\nstatic Option<MemoryStream> OpenOrNone() => default;\n");
        test.TestState.OutputKind = OutputKind.ConsoleApplication;
        await test.RunAsync(TestContext.Current.CancellationToken);
    }

    // Reported, but a Switch appended to the statement could not dispose the value: Where may already have dropped it, the content is
    // only IAsyncDisposable, or the other case holds an IAsyncDisposable.
    [Theory]
    [InlineData("OpenOrNone().Where(_ => false);")]
    [InlineData("_ = Option.Some(new AsyncResource());")]
    [InlineData("_ = Either<AsyncResource, MemoryStream>.Right(new MemoryStream());")]
    public async Task ReportsWithoutOfferingAFix(string statement)
    {
        var source = Method($"[|{statement}|]");
        await VerifyFixAsync(source, source);
    }

    [Theory]
    [InlineData("_ = _field;")]
    [InlineData("_ = parameter;")]
    [InlineData("var local = OpenOrNone(); _ = local;")]
    [InlineData("_field.Inspect(_ => { });")]
    [InlineData("_field.Where(_ => true);")]
    [InlineData("_ = Option.Some(_stream);")]
    [InlineData("var stream = new MemoryStream(); _ = Option.Some(stream);")]
    [InlineData("_ = _streams.GetValueOrNone(1);")]
    [InlineData("_ = Option.Some(42);")]
    [InlineData("var kept = OpenOrNone(); kept.Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("OpenOrNone().Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    public async Task DoesNotReportWhatIsOwnedElsewhereOrNotDisposable(string statement)
    {
        var source = Method(statement);
        await VerifyFixAsync(source, source);
    }

    private static async Task VerifyFixAsync(string source, string fixedSource)
        => await CreateTest(source, fixedSource).RunAsync(TestContext.Current.CancellationToken);

    private static VerifyCS.Test CreateTest(string source, string fixedSource)
    {
        var test = new VerifyCS.Test { TestCode = source, FixedCode = fixedSource };
        test.TestState.AdditionalProjects[FunckyProject].Sources.Add(FunckyStubs);
        test.TestState.AdditionalProjectReferences.Add(FunckyProject);
        return test;
    }

    private static string Method(string statement, bool isAsync = false)
        => $$"""
            using System;
            using System.Collections.Generic;
            using System.IO;
            using System.Threading.Tasks;
            using Funcky.Extensions;
            using Funcky.Monads;

            class C
            {
                private Option<MemoryStream> _field;
                private MemoryStream _stream = new MemoryStream();
                private IReadOnlyDictionary<int, MemoryStream> _streams = new Dictionary<int, MemoryStream>();

                {{(isAsync ? "async Task" : "void")}} M(Option<MemoryStream> parameter)
                {
                    {{statement}}
                }

                static Option<MemoryStream> OpenOrNone() => default;

                static Option<MemoryStream> InspectAndOpen() => default;

                static Task<Option<MemoryStream>> OpenAsync() => Task.FromResult(default(Option<MemoryStream>));
            }

            sealed class AsyncResource : IAsyncDisposable
            {
                public ValueTask DisposeAsync() => default;
            }

            sealed class ExplicitResource : IDisposable
            {
                void IDisposable.Dispose() { }
            }
            """;
}
