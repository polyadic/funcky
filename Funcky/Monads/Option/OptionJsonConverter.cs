using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Internal;

namespace Funcky.Monads;

/// <summary>A JSON converter for <see cref="Option{TItem}"/> that serializes <see cref="Option.Some{TItem}"/> transparently and <see cref="Option{TItem}.None"/> as <c>null</c>.</summary>
/// <remarks>On .NET 11 and newer, <see cref="Option{TItem}"/> carries this format itself through a <see cref="JsonConverterAttribute"/>, so registering a converter is not needed.
/// On older frameworks, register this factory, or <see cref="OptionJsonConverter{TItem}"/> for each payload type where native AOT needs a closed converter type.</remarks>
#if AOT
[RequiresDynamicCode("The converter needs to be able to instantiate generics at runtime.")]
#endif
public sealed class OptionJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(Option<>);

    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed.")]
    [UnconditionalSuppressMessage("Trimming", "IL2046:\'RequiresUnreferencedCodeAttribute\' annotations must match across all interface implementations or overrides.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(OptionJsonConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()))!;
}

/// <summary>A JSON converter for <see cref="Option{TItem}"/> that serializes <see cref="Option.Some{TItem}"/> transparently and <see cref="Option{TItem}.None"/> as <c>null</c>.</summary>
public sealed class OptionJsonConverter<TItem> : JsonConverter<Option<TItem>>
    where TItem : notnull
{
    public override Option<TItem> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TItem>(options, typeToConvert);
        return reader.TokenType is JsonTokenType.Null
            ? Option<TItem>.None
            : JsonPayload<TItem>.Read(ref reader, typeToConvert, options);
    }

    public override void Write(Utf8JsonWriter writer, Option<TItem> value, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TItem>(options, typeof(Option<TItem>));
        value.Switch(
            none: writer.WriteNullValue,
            some: item => JsonPayload<TItem>.Write(writer, item, options));
    }
}
