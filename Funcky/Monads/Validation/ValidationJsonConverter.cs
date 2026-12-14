using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Internal;

namespace Funcky.Monads;

/// <summary>A JSON converter for <see cref="Validation{TError, TValid}"/> that serializes a value as an object with a single <c>Valid</c>
/// property, or a single <c>Invalid</c> property holding the array of errors.</summary>
/// <remarks>On .NET 11 and newer, <see cref="Validation{TError, TValid}"/> carries this format itself through a <see cref="JsonConverterAttribute"/>, so registering a converter is not needed.
/// On older frameworks, register this factory, or <see cref="ValidationJsonConverter{TError, TValid}"/> for each payload type where native AOT needs a closed converter type.</remarks>
#if AOT
[RequiresDynamicCode("The converter needs to be able to instantiate generics at runtime.")]
#endif
public sealed class ValidationJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(Validation<,>);

    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed.")]
    [UnconditionalSuppressMessage("Trimming", "IL2046:'RequiresUnreferencedCodeAttribute' annotations must match across all interface implementations or overrides.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(ValidationJsonConverter<,>).MakeGenericType(typeToConvert.GetGenericArguments()))!;
}

/// <summary>A JSON converter for <see cref="Validation{TError, TValid}"/> that serializes a value as <c>{"Valid":…}</c> or
/// <c>{"Invalid":[…]}</c>: the shape of the <see cref="Either{TLeft, TRight}"/> converter, with an array of at least one error.</summary>
/// <remarks>The property names follow <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>, so <see cref="JsonSerializerDefaults.Web"/> writes <c>{"valid":…}</c> and <c>{"invalid":[…]}</c>.</remarks>
public sealed class ValidationJsonConverter<TError, TValid> : JsonConverter<Validation<TError, TValid>>
    where TError : notnull
    where TValid : notnull
{
    private const string ValidName = "Valid";
    private const string InvalidName = "Invalid";

    public override Validation<TError, TValid> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreserving(options, typeToConvert);
        var name = JsonCase.ReadCaseName(ref reader, typeToConvert);
        var validation = JsonCase.Is(name, ValidName, options)
            ? Validation<TError, TValid>.Valid(JsonPayload<TValid>.Read(ref reader, typeToConvert, options))
            : JsonCase.Is(name, InvalidName, options)
                ? Validation<TError, TValid>.Invalid(JsonNonEmpty<TError>.Read(ref reader, typeToConvert, options))
                : throw JsonCase.UnknownCase(name, typeToConvert, ValidName, InvalidName, options);
        JsonCase.ReadEndOfCase(ref reader, typeToConvert);
        return validation;
    }

    public override void Write(Utf8JsonWriter writer, Validation<TError, TValid> value, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreserving(options, typeof(Validation<TError, TValid>));
        writer.WriteStartObject();
        value.Switch(
            invalid: errors =>
            {
                writer.WritePropertyName(JsonCase.Name(InvalidName, options));
                JsonNonEmpty<TError>.Write(writer, errors, typeof(Validation<TError, TValid>), options);
            },
            valid: valid =>
            {
                writer.WritePropertyName(JsonCase.Name(ValidName, options));
                JsonPayload<TValid>.Write(writer, valid, options);
            });
        writer.WriteEndObject();
    }
}
