#if ASYNC_SUPPORTED
#pragma warning disable SA1010 // StyleCop support for collection expressions is missing
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Extensions;

/// <summary>The extensions on <see cref="IEnumerable{T}"/> and <see cref="IAsyncEnumerable{T}"/> that combine sequences with
/// monads come in twins. The twins are written by hand, so this test is the safety net that they don't drift apart.</summary>
/// <remarks>An async overload is compared in its synchronous shape: <see cref="IAsyncEnumerable{T}"/> reads as
/// <see cref="IEnumerable{T}"/>, a <see cref="ValueTask{TResult}"/> as its result, a <c>…Async</c> name without the suffix,
/// and <see cref="CancellationToken"/> parameters are dropped, also from delegates. So the overloads that take an async
/// delegate count as the twin of the overload that takes the synchronous delegate.</remarks>
public sealed class AsyncTwinTest
{
    private static readonly string[] Families = ["Partition", "WhereSelect", "Traverse", "Sequence"];

    [Fact]
    public void EverySynchronousOverloadHasAnAsyncTwin()
        => AssertNoneMissing("async twin", Signatures(typeof(Funcky.Extensions.EnumerableExtensions)).Except(Signatures(typeof(Funcky.Extensions.AsyncEnumerableExtensions))));

    [Fact]
    public void EveryAsyncOverloadHasASynchronousTwin()
        => AssertNoneMissing("synchronous twin", Signatures(typeof(Funcky.Extensions.AsyncEnumerableExtensions)).Except(Signatures(typeof(Funcky.Extensions.EnumerableExtensions))));

    /// <summary>Guards the two tests above against passing because reflection found nothing on either side.</summary>
    [Fact]
    public void EveryFamilyIsFoundOnBothSides()
    {
        Assert.All(Families, family => Assert.Contains(Signatures(typeof(Funcky.Extensions.EnumerableExtensions)), signature => signature.StartsWith($"{family}(", StringComparison.Ordinal)));
        Assert.All(Families, family => Assert.Contains(Signatures(typeof(Funcky.Extensions.AsyncEnumerableExtensions)), signature => signature.StartsWith($"{family}(", StringComparison.Ordinal)));
    }

    private static void AssertNoneMissing(string twin, IEnumerable<string> signaturesWithoutTwin)
    {
        var missing = signaturesWithoutTwin.ToList();
        Assert.True(missing.Count == 0, $"These overloads have no {twin}:{Environment.NewLine}{string.Join(Environment.NewLine, missing)}");
    }

    private static ISet<string> Signatures(Type extensions)
        => extensions.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.IsDefined(typeof(ExtensionAttribute)))
            .Where(method => Families.Contains(SynchronousName(method.Name)))
            .Select(Signature)
            .ToHashSet();

    private static string SynchronousName(string name)
        => name.EndsWith("Async", StringComparison.Ordinal) ? name[..^"Async".Length] : name;

    /// <summary>Type parameters are named by their first appearance, so the twins may name and order them differently.</summary>
    private static string Signature(MethodInfo method)
    {
        var typeParameterNames = new Dictionary<Type, string>();
        var parameters = method.GetParameters()
            .Where(parameter => parameter.ParameterType != typeof(CancellationToken))
            .Select(parameter => Normalize(parameter.ParameterType, typeParameterNames))
            .ToList();
        var returnType = Normalize(method.ReturnType, typeParameterNames);

        return $"{SynchronousName(method.Name)}({string.Join(", ", parameters)}) : {returnType}";
    }

    private static string Normalize(Type type, Dictionary<Type, string> typeParameterNames)
    {
        if (type.IsGenericParameter)
        {
            return typeParameterNames.TryGetValue(type, out var existingName)
                ? existingName
                : typeParameterNames[type] = $"T{typeParameterNames.Count}";
        }

        if (!type.IsGenericType)
        {
            return type.Name;
        }

        var definition = type.GetGenericTypeDefinition();
        var arguments = type.GetGenericArguments();

        if (definition == typeof(ValueTask<>))
        {
            return Normalize(arguments[0], typeParameterNames);
        }

        var name = definition == typeof(IAsyncEnumerable<>) ? "IEnumerable" : definition.Name.Split('`')[0];
        var normalizedArguments = arguments
            .Where(argument => argument != typeof(CancellationToken))
            .Select(argument => Normalize(argument, typeParameterNames));

        return $"{name}<{string.Join(", ", normalizedArguments)}>";
    }
}
#endif
