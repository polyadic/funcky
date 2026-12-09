using System.Text.Json;

namespace Funcky.Internal;

/// <summary>The wire format shared by the converters of <see cref="Either{TLeft, TRight}"/> and <see cref="Result{TValidResult}"/>:
/// an object with exactly one property, named after the case, whose value is the payload.</summary>
internal static class JsonCase
{
    /// <summary>The property name for <paramref name="name"/> under the <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>.</summary>
    public static string Name(string name, JsonSerializerOptions options)
        => options.PropertyNamingPolicy?.ConvertName(name) ?? name;

    /// <summary>Whether a property name read from JSON names <paramref name="name"/>, honouring <see cref="JsonSerializerOptions.PropertyNameCaseInsensitive"/>.</summary>
    public static bool Is(string propertyName, string name, JsonSerializerOptions options)
        => string.Equals(
            propertyName,
            Name(name, options),
            options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Checks that the reader is on the start of an object, reads the case's property name and moves to its value.</summary>
    public static string ReadCaseName(ref Utf8JsonReader reader, Type typeToConvert)
    {
        if (reader.TokenType is not JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected an object with one property to read {typeToConvert}, found {reader.TokenType}.");
        }

        if (!reader.Read() || reader.TokenType is not JsonTokenType.PropertyName)
        {
            throw new JsonException($"Expected the object for {typeToConvert} to have exactly one property, found none.");
        }

        var name = reader.GetString()!;
        reader.Read();
        return name;
    }

    /// <summary>Moves past the case's value and checks that the object ends there.</summary>
    public static void ReadEndOfCase(ref Utf8JsonReader reader, Type typeToConvert)
    {
        if (!reader.Read() || reader.TokenType is not JsonTokenType.EndObject)
        {
            throw new JsonException($"Expected the object for {typeToConvert} to have exactly one property, found more.");
        }
    }

    public static JsonException UnknownCase(string name, Type typeToConvert, string firstCase, string secondCase, JsonSerializerOptions options)
        => new($"Unknown property '{name}' for {typeToConvert}, expected '{Name(firstCase, options)}' or '{Name(secondCase, options)}'.");

    public static string ReadString(ref Utf8JsonReader reader, string name, Type typeToConvert)
        => reader.TokenType is JsonTokenType.String
            ? reader.GetString()!
            : throw new JsonException($"Expected a string for '{name}' of {typeToConvert}, found {reader.TokenType}.");
}
