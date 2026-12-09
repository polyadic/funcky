using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky;
using Funcky.Extensions;
using Funcky.Monads;

// Use a few async APIs, so the build verifies that Funcky and Funcky.Async can be referenced
// together on every target framework (on net10.0 and newer Funcky.Async only forwards to Funcky).
var numbers = AsyncSequence.Successors(1, n => ValueTask.FromResult(n + 1)).Take(5);
var first = await numbers.FirstOrNoneAsync();
var sum = (await numbers.MaterializeAsync()).Sum();

Console.WriteLine($"{first} {sum}");

// Round-trip the monads through a source generated context, so trimming and AOT see the converters: on .NET 11 the
// ones the [JsonConverter] attributes of Option, Either and Result bring along, below the ones the context registers.
var order = new Order(first, Either<string, int>.Right(sum), Result.Ok(sum));
var json = JsonSerializer.Serialize(order, OrderContext.Default.Order);
var roundTripped = JsonSerializer.Deserialize(json, OrderContext.Default.Order);

Console.WriteLine(json);

if (roundTripped != order)
{
    throw new InvalidOperationException($"JSON round trip changed the value: {json}");
}

internal sealed record Order(Option<int> First, Either<string, int> Customer, Result<int> Total);

#if !NET11_0_OR_GREATER
// Below .NET 11 the monads carry no converter attribute; closed converter types are the AOT-safe way to register them.
[JsonSourceGenerationOptions(Converters = [typeof(OptionJsonConverter<int>), typeof(EitherJsonConverter<string, int>), typeof(ResultJsonConverter<int>)])]
#endif
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
internal sealed partial class OrderContext : JsonSerializerContext;
