using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Funcky.Analyzers.Disposal;

/// <summary>Reports a discarded call or object creation whose result is a Funcky monad holding a disposable:
/// <c>_ = Option.Some(File.OpenRead(path));</c> or <c>OpenOrNone(path);</c>. Nothing disposes such a value, and the disposal analyzers
/// do not look into Funcky's monads (#1107). A field, property, parameter or local is not reported: it may be owned elsewhere.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DiscardedDisposableMonadAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = $"{DiagnosticName.Prefix}{DiagnosticName.Usage}19";

    /// <summary>The parameter name of the case without the disposable in <c>Switch</c>: <c>none</c>, <c>error</c>, <c>left</c> or <c>invalid</c>.</summary>
    public const string OtherCaseProperty = nameof(OtherCaseProperty);

    /// <summary><c>"true"</c> when the other case's action takes a value (all but <c>none</c>).</summary>
    public const string OtherCaseTakesValueProperty = nameof(OtherCaseTakesValueProperty);

    /// <summary>The parameter name of the case with the disposable in <c>Switch</c>: <c>some</c>, <c>ok</c>, <c>right</c> or <c>valid</c>.</summary>
    public const string ValueCaseProperty = nameof(ValueCaseProperty);

    /// <summary>Present when the value implements <see cref="IDisposable"/>; only then is the synchronous code fix offered.</summary>
    public const string DisposableProperty = nameof(DisposableProperty);

    private static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "A monad holding a disposable is discarded",
        messageFormat: "The {0} returned here holds a disposable '{1}' that is never disposed",
        category: DiagnosticName.Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A call or object creation returns an Option, Result, Either or Validation of a disposable, and the result is discarded, so nothing disposes the value inside. Dispose it, for example with Switch, or keep the monad and dispose its content where it is used.",
        helpLinkUri: DiagnosticName.HelpLink(DiagnosticId));

    /// <summary>The monads and the parameter names of their <c>Switch</c>: the case without the disposable first.</summary>
    private static readonly ImmutableArray<(string MetadataName, string OtherCase, bool OtherCaseTakesValue, string ValueCase)> Monads =
    [
        ("Funcky.Monads.Option`1", "none", false, "some"),
        ("Funcky.Monads.Result`1", "error", true, "ok"),
        ("Funcky.Monads.Either`2", "left", true, "right"),
        ("Funcky.Monads.Validation`2", "invalid", true, "valid"),
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var monads = Monads
            .Select(monad => (Type: context.Compilation.GetTypeByMetadataName(monad.MetadataName), monad.OtherCase, monad.OtherCaseTakesValue, monad.ValueCase))
            .Where(monad => monad.Type is not null)
            .Select(monad => new MonadType(monad.Type!, monad.OtherCase, monad.OtherCaseTakesValue, monad.ValueCase))
            .ToImmutableArray();
        var disposable = context.Compilation.GetTypeByMetadataName("System.IDisposable");
        var asyncDisposable = context.Compilation.GetTypeByMetadataName("System.IAsyncDisposable");

        if (!monads.IsEmpty && disposable is not null)
        {
            context.RegisterOperationAction(AnalyzeExpressionStatement(monads, disposable, asyncDisposable), OperationKind.ExpressionStatement);
        }
    }

    private static Action<OperationAnalysisContext> AnalyzeExpressionStatement(ImmutableArray<MonadType> monads, INamedTypeSymbol disposable, INamedTypeSymbol? asyncDisposable)
        => context =>
        {
            var statement = (IExpressionStatementOperation)context.Operation;
            var discarded = statement.Operation is ISimpleAssignmentOperation { Target: IDiscardOperation } assignment
                ? assignment.Value
                : statement.Operation;

            if (discarded.Type is INamedTypeSymbol { TypeArguments: [.., var valueType] } type
                && monads.FirstOrDefault(monad => SymbolEqualityComparer.Default.Equals(monad.Type, type.OriginalDefinition)) is { } monad
                && Implements(valueType, disposable, asyncDisposable) is var (isDisposable, isAnyDisposable)
                && isAnyDisposable
                && IsFreshValue(discarded))
            {
                var properties = ImmutableDictionary<string, string?>.Empty
                    .Add(OtherCaseProperty, monad.OtherCase)
                    .Add(OtherCaseTakesValueProperty, monad.OtherCaseTakesValue ? "true" : "false")
                    .Add(ValueCaseProperty, monad.ValueCase);

                context.ReportDiagnostic(Diagnostic.Create(
                    Descriptor,
                    statement.Syntax.GetLocation(),
                    isDisposable ? properties.Add(DisposableProperty, "true") : properties,
                    type.Name,
                    valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
            }
        };

    /// <summary>A value that this expression creates or receives from a call, so that nobody else owns it. <c>Inspect…</c> returns its
    /// receiver, so the receiver decides: <c>field.Inspect(log)</c> is not fresh, <c>OpenOrNone(path).Inspect(log)</c> is.</summary>
    private static bool IsFreshValue(IOperation operation)
        => operation switch
        {
            IInvocationOperation { TargetMethod.Name: var name } invocation when name.StartsWith("Inspect", StringComparison.Ordinal)
                => Receiver(invocation) is { } receiver && IsFreshValue(receiver),
            IInvocationOperation or IObjectCreationOperation => true,
            IAwaitOperation { Operation: var awaited } => awaited is IInvocationOperation,
            IConversionOperation { IsImplicit: true, Operand: var operand } => IsFreshValue(operand),
            _ => false,
        };

    private static IOperation? Receiver(IInvocationOperation invocation)
        => invocation.Instance ?? (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments is [var first, ..] ? first.Value : null);

    private static (bool IsDisposable, bool IsAnyDisposable) Implements(ITypeSymbol type, INamedTypeSymbol disposable, INamedTypeSymbol? asyncDisposable)
    {
        var isDisposable = Is(type, disposable);
        return (isDisposable, isDisposable || (asyncDisposable is not null && Is(type, asyncDisposable)));
    }

    private static bool Is(ITypeSymbol type, INamedTypeSymbol @interface)
        => SymbolEqualityComparer.Default.Equals(type, @interface)
            || type.AllInterfaces.Contains(@interface, SymbolEqualityComparer.Default);

    private sealed record MonadType(INamedTypeSymbol Type, string OtherCase, bool OtherCaseTakesValue, string ValueCase);
}
