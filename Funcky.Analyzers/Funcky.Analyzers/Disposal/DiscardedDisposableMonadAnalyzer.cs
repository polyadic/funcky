using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Funcky.Analyzers.Disposal;

/// <summary>Reports a discarded call or object creation whose result is a Funcky monad (or one of its case types) holding a disposable it
/// owns: <c>_ = Option.Some(File.OpenRead(path));</c> or <c>OpenOrNone(path);</c>. Nothing disposes such a value, and the disposal analyzers
/// do not look into Funcky's monads (#1107).</summary>
/// <remarks>Ownership follows the value: a field, property, parameter or local may be owned elsewhere and is not reported; a wrapping factory
/// (<c>Option.Some</c>, <c>Either.Right</c>, …) owns what its argument owns, so <c>Option.Some(_cachedStream)</c> is not reported; Funcky's
/// lookups (<c>GetValueOrNone</c>, <c>FirstOrNone</c>, …) return values the collection still owns. Funcky's methods that return the monad of
/// their receiver pass ownership through, but only <c>Inspect…</c> keeps the value for sure: after <c>Where</c> the value may already be gone,
/// so that chain is reported without a code fix. A user's method is assumed to return what it creates.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DiscardedDisposableMonadAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = $"{DiagnosticName.Prefix}{DiagnosticName.Usage}19";

    /// <summary>Present when a code fix is safe: the value is disposed synchronously, nothing in the chain can drop it, and every
    /// disposable case can be disposed with <see cref="IDisposable"/>.</summary>
    public const string FixableProperty = nameof(FixableProperty);

    /// <summary><c>Switch</c> for a monad, <c>Value</c> for a case type such as <c>Right&lt;T&gt;</c>.</summary>
    public const string FormProperty = nameof(FormProperty);

    public const string SwitchForm = "Switch";

    public const string ValueForm = "Value";

    /// <summary>The parameter name of the case with the disposable in <c>Switch</c>: <c>some</c>, <c>ok</c>, <c>right</c> or <c>valid</c>.</summary>
    public const string ValueCaseProperty = nameof(ValueCaseProperty);

    /// <summary>The parameter name of the other case in <c>Switch</c>: <c>none</c>, <c>error</c>, <c>left</c> or <c>invalid</c>.</summary>
    public const string OtherCaseProperty = nameof(OtherCaseProperty);

    /// <summary>What the other case's action does: <see cref="OtherCaseHasNoValue"/>, <see cref="OtherCaseIgnored"/>,
    /// <see cref="OtherCaseDisposed"/> (an <c>Either</c> whose left value is disposable too) or <see cref="OtherCaseDisposedEach"/>
    /// (the errors of a <c>Validation</c>).</summary>
    public const string OtherCaseActionProperty = nameof(OtherCaseActionProperty);

    public const string OtherCaseHasNoValue = "NoValue";

    public const string OtherCaseIgnored = "Ignored";

    public const string OtherCaseDisposed = "Disposed";

    public const string OtherCaseDisposedEach = "DisposedEach";

    /// <summary>Present when the value's type implements <see cref="IDisposable.Dispose"/> explicitly, so the fix calls it through the interface.</summary>
    public const string ValueExplicitDisposeProperty = nameof(ValueExplicitDisposeProperty);

    /// <summary>The same for the other case's value.</summary>
    public const string OtherExplicitDisposeProperty = nameof(OtherExplicitDisposeProperty);

    private static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "A monad holding a disposable is discarded",
        messageFormat: "The {0} returned here holds a disposable '{1}' that is never disposed",
        category: DiagnosticName.Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A call or object creation returns an Option, Result, Either or Validation of a disposable it owns, and the result is discarded, so nothing disposes the value inside. Dispose it, for example with Switch, or keep the monad and dispose its content where it is used.",
        helpLinkUri: DiagnosticName.HelpLink(DiagnosticId));

    /// <summary>The monads: <c>Switch</c> parameter names, the case without the payload first, and which type argument that case holds.</summary>
    private static readonly ImmutableArray<(string MetadataName, string OtherCase, string ValueCase, OtherCaseContent OtherContent)> MonadDescriptions =
    [
        ("Funcky.Monads.Option`1", "none", "some", OtherCaseContent.None),
        ("Funcky.Monads.Result`1", "error", "ok", OtherCaseContent.Exception),
        ("Funcky.Monads.Either`2", "left", "right", OtherCaseContent.FirstTypeArgument),
        ("Funcky.Monads.Validation`2", "invalid", "valid", OtherCaseContent.EachOfFirstTypeArgument),
    ];

    private static readonly ImmutableArray<string> CaseTypeNames =
        ["Funcky.Monads.Some`1", "Funcky.Monads.Ok`1", "Funcky.Monads.Left`1", "Funcky.Monads.Right`1", "Funcky.Monads.Valid`1"];

    private static readonly ImmutableHashSet<string> WrappingFactoryNames = ImmutableHashSet.Create("Some", "Return", "Ok", "Left", "Right", "Valid");

    /// <summary>Wrap what a function returns, which is as fresh as a user's call.</summary>
    private static readonly ImmutableHashSet<string> TryNames = ImmutableHashSet.Create("Try", "TryAsync");

    private enum OtherCaseContent
    {
        None,
        Exception,
        FirstTypeArgument,
        EachOfFirstTypeArgument,
    }

    private enum Freshness
    {
        /// <summary>The value may be owned elsewhere: not reported.</summary>
        Borrowed,

        /// <summary>Owned and still there: reported with a fix.</summary>
        Owned,

        /// <summary>Owned, but a step of the chain may have dropped it already: reported without a fix.</summary>
        OwnedButMayBeDropped,
    }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var compilation = context.Compilation;
        var monads = MonadDescriptions
            .Select(monad => (Type: compilation.GetTypeByMetadataName(monad.MetadataName), monad.OtherCase, monad.ValueCase, monad.OtherContent))
            .Where(monad => monad.Type is not null)
            .Select(monad => new MonadType(monad.Type!, monad.OtherCase, monad.ValueCase, monad.OtherContent))
            .ToImmutableArray();
        var caseTypes = CaseTypeNames.Select(compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>().ToImmutableArray();
        var disposable = compilation.GetTypeByMetadataName("System.IDisposable");

        if (!monads.IsEmpty && disposable is not null)
        {
            var types = new KnownTypes(monads, caseTypes, disposable, compilation.GetTypeByMetadataName("System.IAsyncDisposable"), monads[0].Type.ContainingAssembly);
            context.RegisterOperationAction(AnalyzeExpressionStatement(types), OperationKind.ExpressionStatement);
        }
    }

    private static Action<OperationAnalysisContext> AnalyzeExpressionStatement(KnownTypes types)
        => context =>
        {
            var statement = (IExpressionStatementOperation)context.Operation;
            var discarded = statement.Operation is ISimpleAssignmentOperation { Target: IDiscardOperation } assignment
                ? assignment.Value
                : statement.Operation;

            if (discarded.Type is not INamedTypeSymbol type)
            {
                return;
            }

            if (types.Monads.FirstOrDefault(monad => SymbolEqualityComparer.Default.Equals(monad.Type, type.OriginalDefinition)) is { } monad
                && type.TypeArguments is [.., var valueType])
            {
                Report(context, statement, type, valueType, types, discarded, SwitchProperties(monad, type, types));
            }
            else if (types.CaseTypes.Contains(type.OriginalDefinition, SymbolEqualityComparer.Default) && type.TypeArguments is [var caseValueType])
            {
                Report(context, statement, type, caseValueType, types, discarded, ImmutableDictionary<string, string?>.Empty.Add(FormProperty, ValueForm));
            }
        };

    private static void Report(OperationAnalysisContext context, IExpressionStatementOperation statement, INamedTypeSymbol type, ITypeSymbol valueType, KnownTypes types, IOperation discarded, ImmutableDictionary<string, string?>? properties)
    {
        if (!types.IsAnyDisposable(valueType))
        {
            return;
        }

        var freshness = Fresh(discarded, types);
        if (freshness is Freshness.Borrowed)
        {
            return;
        }

        var fixable = properties is not null && freshness is Freshness.Owned && types.IsDisposable(valueType);
        var withDisposal = properties is null
            ? ImmutableDictionary<string, string?>.Empty
            : HasPublicDispose(valueType) ? properties : properties.Add(ValueExplicitDisposeProperty, "true");

        context.ReportDiagnostic(Diagnostic.Create(
            Descriptor,
            statement.Syntax.GetLocation(),
            fixable ? withDisposal.Add(FixableProperty, "true") : withDisposal,
            type.Name,
            valueType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    /// <summary>The <c>Switch</c> recipe for the fix, or <see langword="null"/> when the other case holds something that cannot be disposed
    /// synchronously, so there is no safe fix.</summary>
    private static ImmutableDictionary<string, string?>? SwitchProperties(MonadType monad, INamedTypeSymbol type, KnownTypes types)
    {
        var properties = ImmutableDictionary<string, string?>.Empty
            .Add(FormProperty, SwitchForm)
            .Add(ValueCaseProperty, monad.ValueCase)
            .Add(OtherCaseProperty, monad.OtherCase);

        if (monad.OtherContent is OtherCaseContent.None)
        {
            return properties.Add(OtherCaseActionProperty, OtherCaseHasNoValue);
        }

        if (monad.OtherContent is OtherCaseContent.Exception || type.TypeArguments is not [var otherType, ..] || !types.IsAnyDisposable(otherType))
        {
            return properties.Add(OtherCaseActionProperty, OtherCaseIgnored);
        }

        if (!types.IsDisposable(otherType))
        {
            return null;
        }

        var action = monad.OtherContent is OtherCaseContent.EachOfFirstTypeArgument ? OtherCaseDisposedEach : OtherCaseDisposed;
        var withAction = properties.Add(OtherCaseActionProperty, action);
        return HasPublicDispose(otherType) ? withAction : withAction.Add(OtherExplicitDisposeProperty, "true");
    }

    private static Freshness Fresh(IOperation operation, KnownTypes types)
        => operation switch
        {
            IInvocationOperation invocation => FreshInvocation(invocation, types),
            IObjectCreationOperation creation when types.CaseTypes.Contains(creation.Type?.OriginalDefinition, SymbolEqualityComparer.Default)
                => Payload(creation.Arguments) is { } payload ? FreshPayload(payload, types) : Freshness.Borrowed,
            IAwaitOperation { Operation: IInvocationOperation awaited } => FreshInvocation(awaited, types),
            IConversionOperation { OperatorMethod: { } conversionOperator, Operand: var operand } when types.IsFunckyType(conversionOperator.ContainingType)
                => FreshPayload(operand, types),
            IConversionOperation { OperatorMethod: null, IsImplicit: true, Operand: var operand } => Fresh(operand, types),
            _ => Freshness.Borrowed,
        };

    private static Freshness FreshInvocation(IInvocationOperation invocation, KnownTypes types)
    {
        var method = invocation.TargetMethod;

        if (!SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, types.FunckyAssembly))
        {
            return Freshness.Owned;
        }

        if (WrappingFactoryNames.Contains(method.Name))
        {
            return Payload(invocation.Arguments) is { } payload ? FreshPayload(payload, types) : Freshness.Borrowed;
        }

        if (TryNames.Contains(method.Name))
        {
            return Freshness.Owned;
        }

        // A method that returns the monad of its receiver passes it through; only Inspect… is sure to keep the value.
        if (Receiver(invocation) is { } receiver && SymbolEqualityComparer.Default.Equals(receiver.Type, invocation.Type))
        {
            var receiverFreshness = Fresh(receiver, types);
            return method.Name.StartsWith("Inspect", StringComparison.Ordinal) || receiverFreshness is Freshness.Borrowed
                ? receiverFreshness
                : Freshness.OwnedButMayBeDropped;
        }

        // Funcky's lookups (GetValueOrNone, FirstOrNone, …) return what the collection still owns.
        return Freshness.Borrowed;
    }

    /// <summary>Whether the payload handed to a wrapping factory is owned: created here or returned by a call, not a field, parameter or local.</summary>
    private static Freshness FreshPayload(IOperation payload, KnownTypes types)
        => payload switch
        {
            IConversionOperation { OperatorMethod: null, Operand: var operand } => FreshPayload(operand, types),
            IParenthesizedOperation { Operand: var operand } => FreshPayload(operand, types),
            IObjectCreationOperation => Freshness.Owned,
            IInvocationOperation invocation when !SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingAssembly, types.FunckyAssembly) => Freshness.Owned,
            IAwaitOperation { Operation: IInvocationOperation } => Freshness.Owned,
            _ => Freshness.Borrowed,
        };

    private static IOperation? Payload(ImmutableArray<IArgumentOperation> arguments)
        => arguments.FirstOrDefault(argument => argument.Parameter?.OriginalDefinition.Type is ITypeParameterSymbol)?.Value;

    private static IOperation? Receiver(IInvocationOperation invocation)
        => invocation.Instance ?? (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments is [var first, ..] ? first.Value : null);

    /// <summary>Whether <c>value.Dispose()</c> compiles: false for a type that implements <see cref="IDisposable.Dispose"/> only explicitly.</summary>
    private static bool HasPublicDispose(ITypeSymbol type)
        => type is ITypeParameterSymbol || type.TypeKind is TypeKind.Interface || HasPublicDisposeMethod(type);

    private static bool HasPublicDisposeMethod(ITypeSymbol? type)
        => type is not null
            && (type.GetMembers("Dispose").OfType<IMethodSymbol>().Any(method => method is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, Parameters.IsEmpty: true })
                || HasPublicDisposeMethod(type.BaseType));

    private sealed record MonadType(INamedTypeSymbol Type, string OtherCase, string ValueCase, OtherCaseContent OtherContent);

    private sealed record KnownTypes(ImmutableArray<MonadType> Monads, ImmutableArray<INamedTypeSymbol> CaseTypes, INamedTypeSymbol Disposable, INamedTypeSymbol? AsyncDisposable, IAssemblySymbol FunckyAssembly)
    {
        public bool IsDisposable(ITypeSymbol type) => Is(type, Disposable);

        public bool IsAnyDisposable(ITypeSymbol type) => IsDisposable(type) || (AsyncDisposable is not null && Is(type, AsyncDisposable));

        public bool IsFunckyType(INamedTypeSymbol type) => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, FunckyAssembly);

        private static bool Is(ITypeSymbol type, INamedTypeSymbol @interface)
            => SymbolEqualityComparer.Default.Equals(type, @interface) || type.AllInterfaces.Contains(@interface, SymbolEqualityComparer.Default);
    }
}
