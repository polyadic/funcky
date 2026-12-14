using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Funcky.Analyzers.Disposal;

/// <summary>Disposes the content of a discarded monad with its own <c>Switch</c>:
/// <c>_ = OpenOrNone(path);</c> becomes <c>OpenOrNone(path).Switch(none: () => { }, some: disposable => disposable.Dispose());</c>.
/// Only offered when the content implements <see cref="IDisposable"/>: for an <c>IAsyncDisposable</c> a synchronous fix could only
/// fire and forget <c>DisposeAsync</c>. The lambdas are not <c>static</c>, so the fix also compiles with C# 7.3.</summary>
[Shared]
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DisposeDiscardedMonadCodeFix))]
public sealed class DisposeDiscardedMonadCodeFix : CodeFixProvider
{
    private const string DisposableName = "disposable";

    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiscardedDisposableMonadAnalyzer.DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        if (await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not { } root)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            if (diagnostic.Properties.ContainsKey(DiscardedDisposableMonadAnalyzer.DisposableProperty)
                && root.FindNode(diagnostic.Location.SourceSpan) is ExpressionStatementSyntax statement
                && DisposingStatement(statement, diagnostic.Properties) is { } replacement)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Dispose the content with 'Switch'",
                        _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(statement, replacement))),
                        nameof(DisposeDiscardedMonadCodeFix)),
                    diagnostic);
            }
        }
    }

    private static StatementSyntax? DisposingStatement(ExpressionStatementSyntax statement, ImmutableDictionary<string, string?> properties)
    {
        if (!properties.TryGetValue(DiscardedDisposableMonadAnalyzer.OtherCaseProperty, out var otherCase) || otherCase is null
            || !properties.TryGetValue(DiscardedDisposableMonadAnalyzer.ValueCaseProperty, out var valueCase) || valueCase is null)
        {
            return null;
        }

        var discarded = statement.Expression is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.Text: "_" }, Right: var right }
            ? right
            : statement.Expression;
        var receiver = NeedsParentheses(discarded) ? ParenthesizedExpression(discarded.WithoutTrivia()) : discarded.WithoutTrivia();
        var otherCaseParameters = properties.TryGetValue(DiscardedDisposableMonadAnalyzer.OtherCaseTakesValueProperty, out var takesValue) && takesValue == "true"
            ? "_"
            : "()";

        var invocation = ParseExpression(
            $"{receiver.ToFullString()}.Switch({otherCase}: {otherCaseParameters} => {{ }}, {valueCase}: {DisposableName} => {DisposableName}.Dispose())");

        return statement
            .WithExpression(invocation)
            .WithTriviaFrom(statement)
            .WithAdditionalAnnotations(Formatter.Annotation);
    }

    /// <summary>A member access binds tighter than <c>await</c>, a cast or a conditional, so those need parentheses as the receiver.</summary>
    private static bool NeedsParentheses(ExpressionSyntax expression)
        => expression is not (InvocationExpressionSyntax or ObjectCreationExpressionSyntax or MemberAccessExpressionSyntax or IdentifierNameSyntax or ParenthesizedExpressionSyntax or GenericNameSyntax);
}
