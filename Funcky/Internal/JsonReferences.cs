using System.Text.Json;
#if NET6_0_OR_GREATER
using System.Text.Json.Serialization;
#endif
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json.Serialization.Metadata;
#endif

namespace Funcky.Internal;

/// <summary>Funcky's converters serialize their content in calls of their own, and System.Text.Json keeps the reference state of
/// <c>ReferenceHandler.Preserve</c> per call: the content would repeat <c>$id</c> values of the enclosing document and contain <c>$ref</c>s
/// that cannot be resolved (#1116). The converters reject the setting where that can happen instead of writing broken metadata.</summary>
internal static class JsonReferences
{
    /// <summary>For <see cref="NonEmpty{T}"/> and <see cref="Validation{TError, TValid}"/>, whose arrays always carry reference metadata.</summary>
    public static void ThrowIfPreserving(JsonSerializerOptions options, Type typeToConvert)
    {
        if (IsPreserving(options))
        {
            throw NotSupported(typeToConvert);
        }
    }

    /// <summary>For <see cref="Option{TItem}"/>, <see cref="Result{TValidResult}"/> and <see cref="Either{TLeft, TRight}"/>: only a payload that
    /// System.Text.Json would write with reference metadata is a problem, so an <c>Option&lt;int&gt;</c> or <c>Option&lt;string&gt;</c> keeps working.</summary>
    public static void ThrowIfPreservingReferencesOf<TPayload>(JsonSerializerOptions options, Type typeToConvert)
    {
        if (IsPreserving(options) && CanCarryReferenceMetadata<TPayload>(options))
        {
            throw NotSupported(typeToConvert);
        }
    }

    private static bool IsPreserving(JsonSerializerOptions options)
        => options.ReferenceHandler is { } referenceHandler && !IgnoresCycles(referenceHandler);

    /// <summary>Only a type with a converter of its own, such as a number, a string, a date or a nested Funcky monad (which checks its own payload),
    /// is sure to write no reference metadata. An object or collection contract may, a struct too through its members, and <c>object</c>
    /// through its runtime type. Without contract metadata (the netstandard assets) only well-known simple types are let through.</summary>
    private static bool CanCarryReferenceMetadata<TPayload>(JsonSerializerOptions options)
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        => typeof(TPayload) == typeof(object) || options.GetTypeInfo(typeof(TPayload)).Kind is not JsonTypeInfoKind.None;
#else
        => !IsSimple(typeof(TPayload));

    private static bool IsSimple(Type type)
        => type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime)
            || type == typeof(DateTimeOffset) || type == typeof(TimeSpan) || type == typeof(Guid);
#endif

    private static NotSupportedException NotSupported(Type typeToConvert)
        => new($"{typeToConvert} does not support JsonSerializerOptions.ReferenceHandler: its content is serialized separately from the enclosing value, so references could not be preserved across it.");

    // ReferenceHandler.IgnoreCycles only skips cycles and writes no metadata. It is new in System.Text.Json 6.0;
    // the netstandard assets compile against 5.0 and treat every reference handler as preserving.
#if NET6_0_OR_GREATER
    private static bool IgnoresCycles(ReferenceHandler referenceHandler) => ReferenceEquals(referenceHandler, ReferenceHandler.IgnoreCycles);
#else
    private static bool IgnoresCycles(object referenceHandler) => false;
#endif
}
