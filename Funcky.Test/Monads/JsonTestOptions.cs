using System.Text.Json;

namespace Funcky.Test.Monads;

/// <summary>On .NET 11 and newer the monads carry their JSON converters; on older frameworks the tests register the factories.</summary>
internal static class JsonTestOptions
{
    public static JsonSerializerOptions Default { get; } = WithConverters(new JsonSerializerOptions());

    public static JsonSerializerOptions Web { get; } = WithConverters(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    /// <summary>Registers the converters on <paramref name="options"/> where the framework needs it.</summary>
    public static JsonSerializerOptions WithConverters(JsonSerializerOptions options)
    {
#if !JSON_CONVERTER_OPEN_GENERIC
        options.Converters.Add(new OptionJsonConverter());
        options.Converters.Add(new EitherJsonConverter());
        options.Converters.Add(new ResultJsonConverter());
        options.Converters.Add(new ValidationJsonConverter());
        options.Converters.Add(new NonEmptyJsonConverter());
#endif
        return options;
    }
}
