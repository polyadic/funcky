using System.Text.Json;
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json.Serialization.Metadata;
#endif

namespace Funcky.Internal;

/// <summary>A <see cref="NonEmpty{T}"/> on the wire: a JSON array with at least one element. Shared by the converters of
/// <see cref="NonEmpty{T}"/> and of the errors of <see cref="Validation{TError, TValid}"/>.</summary>
/// <remarks>The array is serialized in one call as a <c>T[]</c>, so everything the options apply to the elements (number handling, converters,
/// a source generated context) applies, and a stream-backed writer is flushed once per array, not once per element. A source generated context
/// that knows <typeparamref name="T"/> but not <c>T[]</c> falls back to one call per element.</remarks>
internal static class JsonNonEmpty<T>
    where T : notnull
{
    public static void Write(Utf8JsonWriter writer, NonEmpty<T> values, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreserving(options, typeToConvert);
        var array = values.ToArray();

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        if (options.TryGetTypeInfo(typeof(T[]), out var arrayTypeInfo))
        {
            JsonSerializer.Serialize(writer, array, (JsonTypeInfo<T[]>)arrayTypeInfo);
            return;
        }

        writer.WriteStartArray();
        foreach (var value in array)
        {
            JsonPayload<T>.Write(writer, value, options);
        }

        writer.WriteEndArray();
#else
        JsonSerializer.Serialize(writer, array, options);
#endif
    }

    public static NonEmpty<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreserving(options, typeToConvert);

        if (reader.TokenType is not JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected an array with at least one element to read {typeToConvert}, found {reader.TokenType}.");
        }

        var values = ReadArray(ref reader, typeToConvert, options);

        if (values.Length == 0)
        {
            throw new JsonException($"{typeToConvert} needs at least one element, found an empty array.");
        }

        // A T[] of a reference type reads a JSON null element as null; no element of a NonEmpty can be null.
        return values.Any(value => value is null)
            ? throw new JsonException($"{typeToConvert} cannot hold null.")
            : NonEmpty.Create(values[0], values.Skip(1));
    }

    private static T[] ReadArray(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        if (options.TryGetTypeInfo(typeof(T[]), out var arrayTypeInfo))
        {
            return JsonSerializer.Deserialize(ref reader, (JsonTypeInfo<T[]>)arrayTypeInfo) ?? [];
        }

        var values = new List<T>();
        while (reader.Read() && reader.TokenType is not JsonTokenType.EndArray)
        {
            values.Add(JsonPayload<T>.Read(ref reader, typeToConvert, options));
        }

        return [.. values];
#else
        return JsonSerializer.Deserialize<T[]>(ref reader, options) ?? [];
#endif
    }
}
