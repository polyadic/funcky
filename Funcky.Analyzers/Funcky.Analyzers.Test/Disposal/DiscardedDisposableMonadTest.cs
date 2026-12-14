using Xunit;
using VerifyCS = Funcky.Analyzers.Test.CSharpCodeFixVerifier<Funcky.Analyzers.Disposal.DiscardedDisposableMonadAnalyzer, Funcky.Analyzers.Disposal.DisposeDiscardedMonadCodeFix>;

namespace Funcky.Analyzers.Test.Disposal;

public sealed class DiscardedDisposableMonadTest
{
    private const string FunckyStubs = """

        namespace Funcky.Monads
        {
            using System;

            public readonly struct Option<TItem>
            {
                public void Switch(Action none, Action<TItem> some) { }
                public Option<TItem> Inspect(Action<TItem> inspector) => this;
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
                public static Either<TLeft, TRight> Right(TRight right) => default;
                public void Switch(Action<TLeft> left, Action<TRight> right) { }
            }

            public readonly struct Validation<TError, TValid>
            {
                public static Validation<TError, TValid> Valid(TValid valid) => default;
                public void Switch(Action<object> invalid, Action<TValid> valid) { }
            }
        }
        """;

    private const string Usings = """
        using System;
        using System.IO;
        using System.Threading.Tasks;
        using Funcky.Monads;

        """;

    [Theory]
    [InlineData("_ = Option.Some(new MemoryStream());", "Option.Some(new MemoryStream()).Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("OpenOrNone();", "OpenOrNone().Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("_ = Result.Ok(new MemoryStream());", "Result.Ok(new MemoryStream()).Switch(error: _ => { }, ok: disposable => disposable.Dispose());")]
    [InlineData("_ = Either<string, MemoryStream>.Right(new MemoryStream());", "Either<string, MemoryStream>.Right(new MemoryStream()).Switch(left: _ => { }, right: disposable => disposable.Dispose());")]
    [InlineData("_ = Validation<string, Stream>.Valid(new MemoryStream());", "Validation<string, Stream>.Valid(new MemoryStream()).Switch(invalid: _ => { }, valid: disposable => disposable.Dispose());")]
    [InlineData("OpenOrNone().Inspect(_ => { });", "OpenOrNone().Inspect(_ => { }).Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    public async Task DisposesTheContentOfADiscardedMonad(string statement, string fixedStatement)
        => await VerifyCS.VerifyCodeFixAsync(Method($"[|{statement}|]"), Method(fixedStatement));

    [Fact]
    public async Task ParenthesizesAnAwaitedReceiver()
        => await VerifyCS.VerifyCodeFixAsync(
            Method("[|_ = await OpenAsync();|]", isAsync: true),
            Method("(await OpenAsync()).Switch(none: () => { }, some: disposable => disposable.Dispose());", isAsync: true));

    [Theory]
    [InlineData("_ = _field;")]
    [InlineData("_ = parameter;")]
    [InlineData("var local = OpenOrNone(); _ = local;")]
    [InlineData("_field.Inspect(_ => { });")]
    [InlineData("_ = Option.Some(42);")]
    [InlineData("_ = Option.Some(\"text\");")]
    [InlineData("var kept = OpenOrNone(); kept.Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    [InlineData("OpenOrNone().Switch(none: () => { }, some: disposable => disposable.Dispose());")]
    public async Task DoesNotReportWhatIsOwnedElsewhereOrNotDisposable(string statement)
        => await VerifyCS.VerifyAnalyzerAsync(Method(statement));

    // A synchronous fix could only fire and forget DisposeAsync, so an IAsyncDisposable-only value is reported without a fix.
    [Fact]
    public async Task ReportsAnAsyncDisposableWithoutOfferingAFix()
    {
        var source = Method("[|_ = Option.Some(new AsyncResource());|]");
        await VerifyCS.VerifyCodeFixAsync(source, source);
    }

    private static string Method(string statement, bool isAsync = false)
        => Usings + $$"""
            class C
            {
                private Option<MemoryStream> _field;

                {{(isAsync ? "async Task" : "void")}} M(Option<MemoryStream> parameter)
                {
                    {{statement}}
                }

                static Option<MemoryStream> OpenOrNone() => default;

                static Task<Option<MemoryStream>> OpenAsync() => Task.FromResult(default(Option<MemoryStream>));
            }

            sealed class AsyncResource : IAsyncDisposable
            {
                public ValueTask DisposeAsync() => default;
            }
            """ + FunckyStubs;
}
