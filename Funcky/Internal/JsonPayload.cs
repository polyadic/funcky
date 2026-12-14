using System.Text.Json;
using System.Text.Json.Serialization;
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json.Serialization.Metadata;
#endif

namespace Funcky.Internal;

/// <summary>Reads and writes a monad's payload with whatever the options provide for <typeparamref name="T"/>, so a source generated
/// <c>JsonSerializerContext</c> works as well as reflection, and serializer settings such as <see cref="JsonSerializerOptions.NumberHandling"/>
/// apply to the payload.</summary>
internal static class JsonPayload<T>
    where T : notnull
{
    /// <summary>Writes through the payload's converter: <c>JsonSerializer.Serialize</c> would flush the writer when it ends, which for a writer
    /// over a stream is a stream flush per payload (#1116). The built-in number converters apply the options' <see cref="JsonNumberHandling"/>
    /// only on the serializer's path, so with a number handling other than <see cref="JsonNumberHandling.Strict"/> the serializer still writes.</summary>
    public static void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        if (options.NumberHandling == JsonNumberHandling.Strict && Converter(options) is { } converter)
        {
            converter.Write(writer, value, options);
            return;
        }

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        JsonSerializer.Serialize(writer, value, TypeInfo(options));
#else
        JsonSerializer.Serialize(writer, value, options);
#endif
    }

    /// <summary>Reads the payload at the reader's position. JSON <c>null</c> is accepted only where the payload type reads it as a
    /// value, such as an <see cref="Option{TItem}"/> reading it as <c>None</c>; no Funcky monad holds an actual <c>null</c>.</summary>
    public static T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        var value = JsonSerializer.Deserialize(ref reader, TypeInfo(options));
#else
        var value = JsonSerializer.Deserialize<T>(ref reader, options);
#endif
        return value ?? throw new JsonException($"{typeToConvert} cannot hold null.");
    }

    /// <summary>The converter the serializer would use for <typeparamref name="T"/>, or <see langword="null"/> when it is one for another type
    /// (a converter of a base type, which only the serializer knows how to call).</summary>
    private static JsonConverter<T>? Converter(JsonSerializerOptions options)
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        => options.GetTypeInfo(typeof(T)).Converter as JsonConverter<T>;
#else
        => options.GetConverter(typeof(T)) as JsonConverter<T>;
#endif

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
    private static JsonTypeInfo<T> TypeInfo(JsonSerializerOptions options)
        => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
#endif
}
