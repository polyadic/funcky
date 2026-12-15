using System.Text.Json;
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
#endif

namespace Funcky.Internal;

/// <summary>Reads and writes a monad's payload with whatever the options provide for <typeparamref name="T"/>, so a source generated
/// <c>JsonSerializerContext</c> works as well as reflection, and serializer settings such as <see cref="JsonSerializerOptions.NumberHandling"/>
/// apply to the payload.</summary>
internal static class JsonPayload<T>
    where T : notnull
{
    /// <summary>Writes through the payload's converter where that is equivalent to the serializer: <c>JsonSerializer.Serialize</c> flushes the
    /// writer when it ends, which for a writer over a stream is a stream flush per payload (#1116). See <c>DirectConverter</c> for
    /// where the serializer still writes.</summary>
    public static void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
        var typeInfo = TypeInfo(options);
        if (DirectConverter(typeInfo, options) is { } converter)
        {
            converter.Write(writer, value, options);
        }
        else
        {
            JsonSerializer.Serialize(writer, value, typeInfo);
        }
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

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
    /// <summary>The converter to call directly, or <see langword="null"/> where only the serializer writes the payload correctly:
    /// <list type="bullet">
    /// <item><c>object</c>, whose converter writes <c>{}</c>: the serializer dispatches on the runtime type;</item>
    /// <item>a polymorphic contract, whose <c>$type</c> discriminator the serializer writes;</item>
    /// <item>a type without a contract of its own (a number) whose effective number handling, from its contract or else the options,
    /// changes how it is written: the built-in number converters apply it only on the serializer's path. Reading flags such as
    /// <see cref="JsonNumberHandling.AllowReadingFromString"/> do not count;</item>
    /// <item>a converter of another type (a base type's), which only the serializer can call.</item>
    /// </list>
    /// An object or collection contract applies its number handling itself, also when its converter is called directly.</summary>
    private static JsonConverter<T>? DirectConverter(JsonTypeInfo<T> typeInfo, JsonSerializerOptions options)
        => typeof(T) != typeof(object)
            && typeInfo.PolymorphismOptions is null
            && !(typeInfo.Kind is JsonTypeInfoKind.None && ChangesWrittenNumbers(typeInfo.NumberHandling ?? options.NumberHandling))
                ? typeInfo.Converter as JsonConverter<T>
                : null;

    private static bool ChangesWrittenNumbers(JsonNumberHandling numberHandling)
        => (numberHandling & (JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowNamedFloatingPointLiterals)) != 0;

    private static JsonTypeInfo<T> TypeInfo(JsonSerializerOptions options)
        => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
#endif
}
