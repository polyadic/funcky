#pragma warning disable SA1010 // StyleCop support for collection expressions is missing
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Monads;

/// <summary>Every monad can be traversed and sequenced through every outer type Funcky supports. The overloads are
/// written by hand, so this test is the safety net that a new outer type, or a new monad, gets the whole row.</summary>
public sealed class TraversableMatrixTest
{
    private static readonly Type[] InnerTypes = [typeof(Option<>), typeof(Either<,>), typeof(Result<>)];

    private static readonly Type[] OuterTypes =
    [
        typeof(Option<>),
        typeof(Either<,>),
        typeof(Result<>),
        typeof(Lazy<>),
        typeof(IEnumerable<>),
        typeof(Reader<,>),
#if ASYNC_SUPPORTED
        typeof(IAsyncEnumerable<>),
        typeof(Task<>),
        typeof(ValueTask<>),
#endif
    ];

    [Fact]
    public void EveryMonadHasTraverseAndSequenceForEveryOuterType()
    {
        var extensionMethods = ExtensionMethods().ToList();

        var missing =
            from inner in InnerTypes
            from outer in OuterTypes
            where inner != outer
            from overload in new[] { (Name: "Traverse", IsMatch: (Func<MethodInfo, Type, Type, bool>)IsTraverse), (Name: "Sequence", IsMatch: IsSequence) }
            where !extensionMethods.Any(method => method.Name == overload.Name && overload.IsMatch(method, inner, outer))
            select $"{overload.Name}: {Display(inner)} inside {Display(outer)}";

        var missingList = missing.ToList();
        Assert.True(missingList.Count == 0, $"These overloads are missing:{Environment.NewLine}{string.Join(Environment.NewLine, missingList)}");
    }

    private static IEnumerable<MethodInfo> ExtensionMethods()
        => typeof(Option<>).Assembly.GetExportedTypes()
            .Where(type => type is { IsAbstract: true, IsSealed: true })
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(method => method.IsDefined(typeof(ExtensionAttribute)));

    /// <summary><c>Outer&lt;Inner&lt;T&gt;&gt; Traverse(this Inner&lt;TSource&gt;, Func&lt;TSource, Outer&lt;T&gt;&gt;)</c>.</summary>
    private static bool IsTraverse(MethodInfo method, Type inner, Type outer)
        => method.GetParameters() is [var source, { ParameterType: var selector }]
           && Is(source.ParameterType, inner)
           && Is(selector, typeof(Func<,>)) && Is(selector.GetGenericArguments()[1], outer)
           && Is(method.ReturnType, outer) && Is(LastTypeArgument(method.ReturnType), inner);

    /// <summary><c>Outer&lt;Inner&lt;T&gt;&gt; Sequence(this Inner&lt;Outer&lt;T&gt;&gt;)</c>.</summary>
    private static bool IsSequence(MethodInfo method, Type inner, Type outer)
        => method.GetParameters() is [var source]
           && Is(source.ParameterType, inner) && Is(LastTypeArgument(source.ParameterType), outer)
           && Is(method.ReturnType, outer) && Is(LastTypeArgument(method.ReturnType), inner);

    private static bool Is(Type type, Type genericTypeDefinition)
        => type.IsGenericType && type.GetGenericTypeDefinition() == genericTypeDefinition;

    private static Type LastTypeArgument(Type type)
        => type.GetGenericArguments().Last();

    private static string Display(Type genericTypeDefinition)
        => genericTypeDefinition.Name.Split('`')[0];
}
