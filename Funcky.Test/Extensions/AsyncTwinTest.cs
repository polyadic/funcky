#if ASYNC_SUPPORTED
#pragma warning disable SA1010 // StyleCop support for collection expressions is missing
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Funcky.Test.Extensions;

/// <summary>The extensions on <see cref="IEnumerable{T}"/> and <see cref="IAsyncEnumerable{T}"/> that combine sequences with
/// monads come in twins. The twins are written by hand, so this test is the safety net that they don't drift apart.</summary>
/// <remarks><para>An async overload is compared in its synchronous shape: <see cref="IAsyncEnumerable{T}"/> reads as
/// <see cref="IEnumerable{T}"/>, a <see cref="ValueTask{TResult}"/> as its result, a <c>…Async</c> name without the suffix,
/// and <see cref="CancellationToken"/> parameters are dropped.</para>
/// <para>A delegate that is itself async (<c>Func&lt;T, CancellationToken, ValueTask&lt;R&gt;&gt;</c>) reads as
/// <c>AsyncFunc&lt;T, R&gt;</c>, so it never stands in for the overload with the synchronous delegate. Which overloads
/// also take an async delegate is a choice per family, not a rule, so they are listed in
/// <see cref="AsyncDelegateOverloads"/>.</para></remarks>
public sealed class AsyncTwinTest
{
    private const string AsyncDelegate = "AsyncFunc<";
    private const string SynchronousDelegate = "Func<";

    private static readonly string[] Families = ["Partition", "WhereSelect", "Traverse", "Sequence"];

    /// <summary>The async overloads that take an async delegate, next to their twin with the synchronous delegate.</summary>
    private static readonly string[] AsyncDelegateOverloads =
    [
        "Partition(IEnumerable<T0>, AsyncFunc<T0, Boolean>) : Partitions<T0>",
        "Partition(IEnumerable<T0>, AsyncFunc<T0, Boolean>, AsyncFunc<IReadOnlyList<T0>, IReadOnlyList<T0>, T1>) : T1",
        "WhereSelect(IEnumerable<T0>, AsyncFunc<T0, Option<T1>>) : IEnumerable<T1>",
        "WhereSelect(IEnumerable<T0>, AsyncFunc<T0, Int32, Option<T1>>) : IEnumerable<T1>",
    ];

    [Fact]
    public void EverySynchronousOverloadHasAnAsyncTwin()
        => AssertEmpty(
            "These overloads have no async twin",
            SynchronousSignatures().Except(AsyncSignatures()));

    [Fact]
    public void EveryAsyncOverloadHasASynchronousTwin()
        => AssertEmpty(
            "These overloads have no synchronous twin",
            AsyncSignatures().Select(WithSynchronousDelegates).Except(SynchronousSignatures()));

    [Fact]
    public void EveryListedOverloadWithAnAsyncDelegateExists()
        => AssertEmpty(
            "These overloads with an async delegate are missing",
            AsyncDelegateOverloads.Except(AsyncSignatures()));

    [Fact]
    public void EveryOverloadWithAnAsyncDelegateIsListed()
        => AssertEmpty(
            $"These overloads with an async delegate are not in {nameof(AsyncDelegateOverloads)}; add them there",
            AsyncSignatures().Where(signature => signature.Contains(AsyncDelegate, StringComparison.Ordinal)).Except(AsyncDelegateOverloads));

    /// <summary>Guards the tests above against passing because reflection found nothing on either side.</summary>
    [Fact]
    public void EveryFamilyIsFoundOnBothSides()
    {
        Assert.All(Families, family => Assert.Contains(SynchronousSignatures(), signature => signature.StartsWith($"{family}(", StringComparison.Ordinal)));
        Assert.All(Families, family => Assert.Contains(AsyncSignatures(), signature => signature.StartsWith($"{family}(", StringComparison.Ordinal)));
    }

    private static void AssertEmpty(string heading, IEnumerable<string> signatures)
    {
        var listed = signatures.ToList();
        Assert.True(listed.Count == 0, $"{heading}:{Environment.NewLine}{string.Join(Environment.NewLine, listed)}");
    }

    private static ISet<string> SynchronousSignatures() => Signatures(typeof(Funcky.Extensions.EnumerableExtensions));

    private static ISet<string> AsyncSignatures() => Signatures(typeof(Funcky.Extensions.AsyncEnumerableExtensions));

    private static string WithSynchronousDelegates(string signature)
        => signature.Replace(AsyncDelegate, SynchronousDelegate, StringComparison.Ordinal);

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

        var name = definition == typeof(IAsyncEnumerable<>)
            ? "IEnumerable"
            : IsAsyncDelegate(definition, arguments)
                ? "AsyncFunc"
                : definition.Name.Split('`')[0];
        var normalizedArguments = arguments
            .Where(argument => argument != typeof(CancellationToken))
            .Select(argument => Normalize(argument, typeParameterNames));

        return $"{name}<{string.Join(", ", normalizedArguments)}>";
    }

    /// <summary>A <c>Func</c> that takes a <see cref="CancellationToken"/> and returns a <see cref="ValueTask{TResult}"/>.</summary>
    private static bool IsAsyncDelegate(Type definition, Type[] arguments)
        => definition.Name.StartsWith("Func`", StringComparison.Ordinal)
            && arguments.Contains(typeof(CancellationToken))
            && arguments[^1] is { IsGenericType: true } result
            && result.GetGenericTypeDefinition() == typeof(ValueTask<>);
}
#endif
