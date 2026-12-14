using System.Text.Json;
#if NET6_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace Funcky.Internal;

/// <summary>The converters of <see cref="NonEmpty{T}"/> and <see cref="Validation{TError, TValid}"/> serialize their content in calls of their
/// own, and System.Text.Json keeps the reference state of <c>ReferenceHandler.Preserve</c> per call. Their output would repeat <c>$id</c>
/// values and contain <c>$ref</c>s that cannot be resolved, so they reject the setting instead.</summary>
internal static class JsonReferences
{
    public static void ThrowIfPreserving(JsonSerializerOptions options, Type typeToConvert)
    {
        if (options.ReferenceHandler is { } referenceHandler && !IgnoresCycles(referenceHandler))
        {
            throw new NotSupportedException(
                $"{typeToConvert} does not support JsonSerializerOptions.ReferenceHandler: its content is serialized separately from the enclosing value, so references could not be preserved across it.");
        }
    }

    // ReferenceHandler.IgnoreCycles only skips cycles and writes no metadata. It is new in System.Text.Json 6.0;
    // the netstandard assets compile against 5.0 and reject every reference handler.
#if NET6_0_OR_GREATER
    private static bool IgnoresCycles(ReferenceHandler referenceHandler) => ReferenceEquals(referenceHandler, ReferenceHandler.IgnoreCycles);
#else
    private static bool IgnoresCycles(object referenceHandler) => false;
#endif
}
