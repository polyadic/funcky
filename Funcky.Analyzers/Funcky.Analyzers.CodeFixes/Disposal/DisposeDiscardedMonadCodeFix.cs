using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using static Funcky.Analyzers.Disposal.DiscardedDisposableMonadAnalyzer;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Funcky.Analyzers.Disposal;

/// <summary>Disposes the content of a discarded monad: with its own <c>Switch</c>
/// (<c>OpenOrNone(path).Switch(none: () => { }, some: disposable => disposable.Dispose());</c>), or <c>.Value.Dispose()</c> for a case type.
/// A disposable other case is disposed as well, every error of a <c>Validation</c> one by one, and an explicit <see cref="IDisposable"/>
/// implementation is called through the interface. Only offered where the analyzer marked it safe (see <see cref="FixableProperty"/>).
/// The lambdas are not <c>static</c> and their parameter names are chosen not to clash with anything in scope, so the fix compiles with C# 7.3.</summary>
[Shared]
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DisposeDiscardedMonadCodeFix))]
public sealed class DisposeDiscardedMonadCodeFix : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        if (await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not { } root
            || await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false) is not { } semanticModel)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            // A top-level statement is wrapped in a GlobalStatementSyntax of the same span; the innermost node is the statement.
            if (diagnostic.Properties.ContainsKey(FixableProperty)
                && root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is ExpressionStatementSyntax statement
                && DisposingStatement(statement, diagnostic.Properties, semanticModel) is { } replacement)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        "Dispose the content",
                        _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(statement, replacement))),
                        nameof(DisposeDiscardedMonadCodeFix)),
                    diagnostic);
            }
        }
    }

    private static StatementSyntax? DisposingStatement(ExpressionStatementSyntax statement, ImmutableDictionary<string, string?> properties, SemanticModel semanticModel)
    {
        var discarded = statement.Expression is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.Text: "_" }, Right: var right }
            ? right
            : statement.Expression;
        var receiver = (NeedsParentheses(discarded) ? ParenthesizedExpression(discarded.WithoutTrivia()) : discarded.WithoutTrivia()).ToFullString();
        var names = new NameSource(semanticModel, statement.SpanStart, discarded);

        var expression = Property(properties, FormProperty) switch
        {
            ValueForm => names.Dispose($"{receiver}.Value", properties.ContainsKey(ValueExplicitDisposeProperty)),
            SwitchForm => SwitchInvocation(receiver, properties, names),
            _ => null,
        };

        return expression is null
            ? null
            : statement
                .WithExpression(ParseExpression(expression))
                .WithTriviaFrom(statement)
                .WithAdditionalAnnotations(Formatter.Annotation);
    }

    private static string? SwitchInvocation(string receiver, ImmutableDictionary<string, string?> properties, NameSource names)
    {
        if (Property(properties, ValueCaseProperty) is not { } valueCase || Property(properties, OtherCaseProperty) is not { } otherCase)
        {
            return null;
        }

        var value = names.Next("disposable");
        var valueAction = $"{value} => {names.Dispose(value, properties.ContainsKey(ValueExplicitDisposeProperty))}";
        var otherExplicit = properties.ContainsKey(OtherExplicitDisposeProperty);
        var otherAction = Property(properties, OtherCaseActionProperty) switch
        {
            OtherCaseHasNoValue => "() => { }",
            OtherCaseIgnored => $"{names.Next("_")} => {{ }}",
            OtherCaseDisposed => names.Next("other") is var other ? $"{other} => {names.Dispose(other, otherExplicit)}" : null,
            OtherCaseDisposedEach => (names.Next("errors"), names.Next("error")) is var (errors, error)
                ? $"{errors} => {{ foreach (var {error} in {errors}) {{ {names.Dispose(error, otherExplicit)}; }} }}"
                : null,
            _ => null,
        };

        return otherAction is null ? null : $"{receiver}.Switch({otherCase}: {otherAction}, {valueCase}: {valueAction})";
    }

    private static string? Property(ImmutableDictionary<string, string?> properties, string key)
        => properties.TryGetValue(key, out var value) ? value : null;

    /// <summary>A member access binds tighter than <c>await</c>, a cast or a conditional, so those need parentheses as the receiver.</summary>
    private static bool NeedsParentheses(ExpressionSyntax expression)
        => expression is not (InvocationExpressionSyntax or ObjectCreationExpressionSyntax or MemberAccessExpressionSyntax or IdentifierNameSyntax or ParenthesizedExpressionSyntax or GenericNameSyntax);

    /// <summary>Parameter names that clash neither with a symbol visible at the statement nor with an identifier in the discarded expression,
    /// nor with each other: a lambda parameter of the same name as an enclosing local is an error before C# 8 (CS0136).</summary>
    private sealed class NameSource(SemanticModel semanticModel, int position, ExpressionSyntax expression)
    {
        private readonly HashSet<string> _taken = [.. expression.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText)];

        public string Next(string preferred)
        {
            var name = preferred;
            for (var suffix = 2; _taken.Contains(name) || !semanticModel.LookupSymbols(position, name: name).IsEmpty; suffix++)
            {
                name = preferred == "_" ? new string('_', suffix) : $"{preferred}{suffix}";
            }

            _taken.Add(name);
            return name;
        }

        /// <summary>Calls <c>Dispose</c>, through the interface for an explicit implementation, which is named as briefly as the scope allows.</summary>
        public string Dispose(string value, bool explicitImplementation)
            => explicitImplementation ? $"(({DisposableTypeName()}){value}).Dispose()" : $"{value}.Dispose()";

        private string DisposableTypeName()
            => semanticModel.LookupNamespacesAndTypes(position, name: nameof(IDisposable)) is [INamedTypeSymbol { ContainingNamespace.Name: "System", ContainingNamespace.ContainingNamespace.IsGlobalNamespace: true }]
                ? nameof(IDisposable)
                : "System.IDisposable";
    }
}
