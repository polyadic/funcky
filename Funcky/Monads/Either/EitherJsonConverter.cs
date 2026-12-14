using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Internal;

namespace Funcky.Monads;

/// <summary>A JSON converter for <see cref="Either{TLeft, TRight}"/> that serializes a value as an object with a single <c>Left</c> or <c>Right</c> property.</summary>
/// <remarks>On .NET 11 and newer, <see cref="Either{TLeft, TRight}"/> carries this format itself through a <see cref="JsonConverterAttribute"/>, so registering a converter is not needed.
/// On older frameworks, register this factory, or <see cref="EitherJsonConverter{TLeft, TRight}"/> for each payload type where native AOT needs a closed converter type.</remarks>
#if AOT
[RequiresDynamicCode("The converter needs to be able to instantiate generics at runtime.")]
#endif
public sealed class EitherJsonConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(Either<,>);

    [RequiresUnreferencedCode("JSON serialization and deserialization might require types that cannot be statically analyzed.")]
    [UnconditionalSuppressMessage("Trimming", "IL2046:\'RequiresUnreferencedCodeAttribute\' annotations must match across all interface implementations or overrides.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(EitherJsonConverter<,>).MakeGenericType(typeToConvert.GetGenericArguments()))!;
}

/// <summary>A JSON converter for <see cref="Either{TLeft, TRight}"/> that serializes a value as an object with a single <c>Left</c> or <c>Right</c> property.</summary>
/// <remarks>The property names follow <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>, so <see cref="JsonSerializerDefaults.Web"/> writes <c>{"left":…}</c> and <c>{"right":…}</c>.</remarks>
public sealed class EitherJsonConverter<TLeft, TRight> : JsonConverter<Either<TLeft, TRight>>
    where TLeft : notnull
    where TRight : notnull
{
    private const string LeftName = "Left";
    private const string RightName = "Right";

    public override Either<TLeft, TRight> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TLeft>(options, typeToConvert);
        JsonReferences.ThrowIfPreservingReferencesOf<TRight>(options, typeToConvert);
        var name = JsonCase.ReadCaseName(ref reader, typeToConvert);
        var either = JsonCase.Is(name, LeftName, options)
            ? Either<TLeft, TRight>.Left(JsonPayload<TLeft>.Read(ref reader, typeToConvert, options))
            : JsonCase.Is(name, RightName, options)
                ? Either<TLeft, TRight>.Right(JsonPayload<TRight>.Read(ref reader, typeToConvert, options))
                : throw JsonCase.UnknownCase(name, typeToConvert, LeftName, RightName, options);
        JsonCase.ReadEndOfCase(ref reader, typeToConvert);
        return either;
    }

    public override void Write(Utf8JsonWriter writer, Either<TLeft, TRight> value, JsonSerializerOptions options)
    {
        JsonReferences.ThrowIfPreservingReferencesOf<TLeft>(options, typeof(Either<TLeft, TRight>));
        JsonReferences.ThrowIfPreservingReferencesOf<TRight>(options, typeof(Either<TLeft, TRight>));
        writer.WriteStartObject();
        value.Switch(
            left: WriteValue<TLeft>(LeftName, writer, options),
            right: WriteValue<TRight>(RightName, writer, options));
        writer.WriteEndObject();
    }

    private static Action<T> WriteValue<T>(string name, Utf8JsonWriter writer, JsonSerializerOptions options)
        where T : notnull
    {
        return value =>
        {
            writer.WritePropertyName(JsonCase.Name(name, options));
            JsonPayload<T>.Write(writer, value, options);
        };
    }
}
