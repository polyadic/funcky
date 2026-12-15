using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Internal;

namespace Funcky.Monads;

/// <summary>A JSON converter for <see cref="Result{TValidResult}"/> that serializes a value as an object with a single <c>Ok</c> or <c>Error</c> property.</summary>
/// <remarks>On .NET 11 and newer, <see cref="Result{TValidResult}"/> carries this format itself through a <see cref="JsonConverterAttribute"/>, so registering a converter is not needed.
/// On older frameworks, register this factory, or <see cref="ResultJsonConverter{TValidResult}"/> for each payload type where native AOT needs a closed converter type.</remarks>
#if AOT
[RequiresDynamicCode("The converter needs to be able to instantiate generics at runtime.")]
#endif
public sealed class ResultJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(Result<>);

    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed.")]
    [UnconditionalSuppressMessage("Trimming", "IL2046:\'RequiresUnreferencedCodeAttribute\' annotations must match across all interface implementations or overrides.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(ResultJsonConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()))!;
}

/// <summary>A JSON converter for <see cref="Result{TValidResult}"/> that serializes a value as an object with a single <c>Ok</c> or <c>Error</c> property.</summary>
/// <remarks>
/// <para>The error is written as an object with the exception's <c>Type</c> (its full name) and <c>Message</c>.
/// Reading it gives an error result that holds a <see cref="DeserializedException"/> with both; the original exception type is never instantiated.</para>
/// <para>The property names follow <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>, so <see cref="JsonSerializerDefaults.Web"/> writes <c>{"ok":…}</c> and <c>{"error":{"type":…,"message":…}}</c>.</para>
/// </remarks>
public sealed class ResultJsonConverter<TValidResult> : JsonConverter<Result<TValidResult>>
    where TValidResult : notnull
{
    private const string OkName = "Ok";
    private const string ErrorName = "Error";
    private const string TypeName = "Type";
    private const string MessageName = "Message";

    public override Result<TValidResult> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TValidResult>(options, typeToConvert);
        var name = JsonCase.ReadCaseName(ref reader, typeToConvert);
        var result = JsonCase.Is(name, OkName, options)
            ? Result.Ok(JsonPayload<TValidResult>.Read(ref reader, typeToConvert, options))
            : JsonCase.Is(name, ErrorName, options)
                ? Result<TValidResult>.Error(ReadError(ref reader, typeToConvert, options))
                : throw JsonCase.UnknownCase(name, typeToConvert, OkName, ErrorName, options);
        JsonCase.ReadEndOfCase(ref reader, typeToConvert);
        return result;
    }

    public override void Write(Utf8JsonWriter writer, Result<TValidResult> value, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TValidResult>(options, typeof(Result<TValidResult>));
        writer.WriteStartObject();
        value.Switch(
            error: error =>
            {
                writer.WritePropertyName(JsonCase.Name(ErrorName, options));
                WriteError(writer, error, options);
            },
            ok: ok =>
            {
                writer.WritePropertyName(JsonCase.Name(OkName, options));
                JsonPayload<TValidResult>.Write(writer, ok, options);
            });
        writer.WriteEndObject();
    }

    private static DeserializedException ReadError(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected an object with '{JsonCase.Name(TypeName, options)}' and '{JsonCase.Name(MessageName, options)}' for the error of {typeToConvert}, found {reader.TokenType}.");
        }

        string? type = null;
        string? message = null;

        while (reader.Read() && reader.TokenType is JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            reader.Read();

            if (JsonCase.Is(name, TypeName, options))
            {
                type = JsonCase.ReadString(ref reader, name, typeToConvert);
            }
            else if (JsonCase.Is(name, MessageName, options))
            {
                message = JsonCase.ReadString(ref reader, name, typeToConvert);
            }
            else
            {
                reader.Skip();
            }
        }

        return new DeserializedException(
            type ?? throw new JsonException($"The error of {typeToConvert} has no '{JsonCase.Name(TypeName, options)}'."),
            message ?? throw new JsonException($"The error of {typeToConvert} has no '{JsonCase.Name(MessageName, options)}'."));
    }

    private static void WriteError(Utf8JsonWriter writer, Exception error, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString(JsonCase.Name(TypeName, options), error is DeserializedException deserialized ? deserialized.TypeName : error.GetType().FullName);
        writer.WriteString(JsonCase.Name(MessageName, options), error.Message);
        writer.WriteEndObject();
    }
}
