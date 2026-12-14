using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Internal;

namespace Funcky;

/// <summary>A JSON converter for <see cref="NonEmpty{T}"/> that reads and writes a JSON array, and rejects an empty one.</summary>
/// <remarks>On .NET 11 and newer, <see cref="NonEmpty{T}"/> carries this format itself through a <see cref="JsonConverterAttribute"/>, so registering a converter is not needed.
/// On older frameworks, register this factory, or <see cref="NonEmptyJsonConverter{T}"/> for each element type where native AOT needs a closed converter type.
/// Without a converter, a <see cref="NonEmpty{T}"/> is written as an array, but cannot be read.</remarks>
#if AOT
[RequiresDynamicCode("The converter needs to be able to instantiate generics at runtime.")]
#endif
public sealed class NonEmptyJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(NonEmpty<>);

    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed.")]
    [UnconditionalSuppressMessage("Trimming", "IL2046:'RequiresUnreferencedCodeAttribute' annotations must match across all interface implementations or overrides.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(NonEmptyJsonConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()))!;
}

/// <summary>A JSON converter for <see cref="NonEmpty{T}"/> that reads and writes a JSON array, and rejects an empty one.</summary>
public sealed class NonEmptyJsonConverter<T> : JsonConverter<NonEmpty<T>>
    where T : notnull
{
    public override NonEmpty<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => JsonNonEmpty<T>.Read(ref reader, typeToConvert, options);

    public override void Write(Utf8JsonWriter writer, NonEmpty<T> value, JsonSerializerOptions options)
        => JsonNonEmpty<T>.Write(writer, value, typeof(NonEmpty<T>), options);
}
