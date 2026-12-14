using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Funcky.BuiltinAnalyzers;

/// <summary>Suppresses the disposal warnings of CA2000 and IDisposableAnalyzers where a disposable is handed to a Funcky monad or taken out of one (#1058).</summary>
/// <remarks>Both analyzers only know ownership transfers into BCL types (<c>Task.FromResult</c>, tuples) or into code they can read as source.
/// A packaged Funcky looks to them like a method that ignores its argument, so <c>Option.Some(File.OpenRead(path))</c> is reported as a leak,
/// and disposing the value in <c>Match</c> as disposing something injected. The monad carries the disposable on; whoever takes it out
/// disposes it. A monad holding a disposable that is never taken out is a real leak these analyzers do not see either way (#1107).</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DisposableOwnershipSuppressor : DiagnosticSuppressor
{
    private const string PassedToMonad = "The disposable is passed to a Funcky monad, which carries it on; whoever takes it out of the monad disposes it.";

    private static readonly SuppressionDescriptor DisposeObjectsBeforeLosingScope = new("Funcky-Suppress-CA2000", "CA2000", PassedToMonad);

    private static readonly SuppressionDescriptor DoNotIgnoreCreated = new("Funcky-Suppress-IDISP004", "IDISP004", PassedToMonad);

    private static readonly SuppressionDescriptor DisposeCreated = new(
        "Funcky-Suppress-IDISP001",
        "IDISP001",
        "The local is a Funcky monad, which carries the disposable on; whoever takes it out of the monad disposes it.");

    private static readonly SuppressionDescriptor ReturnTypeShouldIndicateDisposal = new(
        "Funcky-Suppress-IDISP005",
        "IDISP005",
        "The return type is a Funcky monad, which carries the disposable to the caller.");

    private static readonly SuppressionDescriptor DoNotDisposeInjected = new(
        "Funcky-Suppress-IDISP007",
        "IDISP007",
        "Match and Switch hand the value out of the Funcky monad, together with the responsibility to dispose it.");

    private static readonly ImmutableArray<string> CarrierTypeNames =
    [
        "Funcky.Monads.Option`1", "Funcky.Monads.Some`1",
        "Funcky.Monads.Result`1", "Funcky.Monads.Ok`1",
        "Funcky.Monads.Either`2", "Funcky.Monads.Left`1", "Funcky.Monads.Right`1",
        "Funcky.Monads.Validation`2", "Funcky.Monads.Valid`1",
    ];

    private static readonly ImmutableArray<string> MonadTypeNames =
        ["Funcky.Monads.Option`1", "Funcky.Monads.Result`1", "Funcky.Monads.Either`2", "Funcky.Monads.Validation`2"];

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        => [DisposeObjectsBeforeLosingScope, DoNotIgnoreCreated, DisposeCreated, ReturnTypeShouldIndicateDisposal, DoNotDisposeInjected];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        var carrierTypes = GetTypes(context.Compilation, CarrierTypeNames);
        if (carrierTypes.IsEmpty)
        {
            return;
        }

        var monadTypes = GetTypes(context.Compilation, MonadTypeNames);

        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            if (SupportedSuppressions.FirstOrDefault(descriptor => descriptor.SuppressedDiagnosticId == diagnostic.Id) is { } descriptor
                && GetOperation(context, diagnostic) is { } operation
                && IsOwnershipTransfer(descriptor, operation, carrierTypes, monadTypes))
            {
                context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
            }
        }
    }

    private static bool IsOwnershipTransfer(SuppressionDescriptor descriptor, IOperation operation, ImmutableArray<INamedTypeSymbol> carrierTypes, ImmutableArray<INamedTypeSymbol> monadTypes)
        => descriptor.SuppressedDiagnosticId switch
        {
            "IDISP001" => operation switch
            {
                // IDISP001 marks the whole declaration (Option<FileStream> stream = File.OpenRead(path)), sometimes only the declarator.
                IVariableDeclarationGroupOperation or IVariableDeclarationOperation or IVariableDeclaratorOperation
                    => operation.DescendantsAndSelf().OfType<IVariableDeclaratorOperation>().All(declarator => IsOneOf(declarator.Symbol.Type, carrierTypes)),
                _ => FlowsIntoCarrier(operation, carrierTypes),
            },
            "IDISP007" => IsHandedOutByMatch(operation, monadTypes),
            _ => FlowsIntoCarrier(operation, carrierTypes),
        };

    /// <summary>Follows the value through parentheses and reference conversions (<c>FileStream</c> to <c>Stream</c>) to a Funcky
    /// factory that wraps it, a case type constructor, or a user-defined conversion to a monad (<c>return stream;</c> in a method that returns an option).</summary>
    private static bool FlowsIntoCarrier(IOperation operation, ImmutableArray<INamedTypeSymbol> carrierTypes)
    {
        for (var current = operation; current.Parent is { } parent; current = parent)
        {
            switch (parent)
            {
                case IConversionOperation conversion when IsOneOf(conversion.Type, carrierTypes):
                    return true;
                case IConversionOperation or IParenthesizedOperation:
                    continue;
                case IArgumentOperation { Parent: IInvocationOperation invocation }:
                    return IsOneOf(invocation.TargetMethod.ReturnType, carrierTypes)
                        && SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingAssembly, carrierTypes[0].ContainingAssembly);
                case IArgumentOperation { Parent: IObjectCreationOperation creation }:
                    return IsOneOf(creation.Type, carrierTypes);
                default:
                    return false;
            }
        }

        return false;
    }

    /// <summary>A parameter of a lambda that is passed to <c>Match</c> or <c>Switch</c> of a Funcky monad.</summary>
    private static bool IsHandedOutByMatch(IOperation operation, ImmutableArray<INamedTypeSymbol> monadTypes)
        => operation is IParameterReferenceOperation { Parameter.ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } lambda } reference
            && FindLambda(reference, lambda) is { } lambdaOperation
            && SkipDelegateCreation(lambdaOperation).Parent is IArgumentOperation { Parent: IInvocationOperation invocation }
            && invocation.TargetMethod.Name is "Match" or "Switch"
            && IsOneOf(invocation.TargetMethod.ContainingType, monadTypes);

    private static IAnonymousFunctionOperation? FindLambda(IOperation operation, IMethodSymbol lambda)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is IAnonymousFunctionOperation function && SymbolEqualityComparer.Default.Equals(function.Symbol, lambda))
            {
                return function;
            }
        }

        return null;
    }

    private static IOperation SkipDelegateCreation(IOperation operation)
        => operation.Parent is IDelegateCreationOperation creation ? creation : operation;

    private static bool IsOneOf(ITypeSymbol? type, ImmutableArray<INamedTypeSymbol> types)
        => type is INamedTypeSymbol namedType && types.Contains(namedType.OriginalDefinition, SymbolEqualityComparer.Default);

    private static ImmutableArray<INamedTypeSymbol> GetTypes(Compilation compilation, ImmutableArray<string> metadataNames)
        => [.. metadataNames.Select(compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>()];

    private static IOperation? GetOperation(SuppressionAnalysisContext context, Diagnostic diagnostic)
    {
        var location = diagnostic.Location;
        return location.SourceTree is { } syntaxTree
            && syntaxTree.GetRoot(context.CancellationToken) is { } root
            && context.GetSemanticModel(syntaxTree) is { } semanticModel
                ? semanticModel.GetOperation(root.FindNode(location.SourceSpan, getInnermostNodeForTie: true), context.CancellationToken)
                : null;
    }
}
