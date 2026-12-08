using System.Text.Json;
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json.Serialization.Metadata;
#else
using System.Text.Json.Serialization;
#endif

namespace Funcky.Internal;

/// <summary>Reads and writes a monad's payload with whatever the options provide for <typeparamref name="T"/>,
/// so a source generated <c>JsonSerializerContext</c> works as well as reflection.</summary>
internal static class JsonPayload<T>
    where T : notnull
{
    public static void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        => JsonSerializer.Serialize(writer, value, TypeInfo(options));
#else
        => Converter(options).Write(writer, value, options);
#endif

    /// <summary>Reads the payload at the reader's position. JSON <c>null</c> is an error, because no Funcky monad holds <c>null</c>.</summary>
    public static T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.Null)
        {
            throw NullPayload(typeToConvert);
        }

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        var value = JsonSerializer.Deserialize(ref reader, TypeInfo(options));
#else
        var value = Converter(options).Read(ref reader, typeof(T), options);
#endif
        return value ?? throw NullPayload(typeToConvert);
    }

    private static JsonException NullPayload(Type typeToConvert)
        => new($"{typeToConvert} cannot hold null.");

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
    private static JsonTypeInfo<T> TypeInfo(JsonSerializerOptions options)
        => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
#else
    private static JsonConverter<T> Converter(JsonSerializerOptions options)
        => (JsonConverter<T>)options.GetConverter(typeof(T));
#endif
}
