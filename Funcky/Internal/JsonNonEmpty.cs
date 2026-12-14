using System.Text.Json;

namespace Funcky.Internal;

/// <summary>A <see cref="NonEmpty{T}"/> on the wire: a JSON array with at least one element, each read and written through
/// <see cref="JsonPayload{T}"/>, so a source generated context needs only <typeparamref name="T"/>. Shared by the converters of
/// <see cref="NonEmpty{T}"/> and of the errors of <see cref="Validation{TError, TValid}"/>.</summary>
internal static class JsonNonEmpty<T>
    where T : notnull
{
    public static void Write(Utf8JsonWriter writer, NonEmpty<T> values, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var value in values)
        {
            JsonPayload<T>.Write(writer, value, options);
        }

        writer.WriteEndArray();
    }

    public static NonEmpty<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected an array with at least one element to read {typeToConvert}, found {reader.TokenType}.");
        }

        var values = new List<T>();
        while (reader.Read() && reader.TokenType is not JsonTokenType.EndArray)
        {
            values.Add(JsonPayload<T>.Read(ref reader, typeToConvert, options));
        }

        return values.Count > 0
            ? NonEmpty.Create(values[0], values.Skip(1))
            : throw new JsonException($"{typeToConvert} needs at least one element, found an empty array.");
    }
}
