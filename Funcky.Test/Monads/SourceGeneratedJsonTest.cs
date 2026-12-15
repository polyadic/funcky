#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Funcky.Test.Monads;

/// <summary>The monads serialize through a source generated context without reflection-based metadata: on .NET 11 through their own attributes, below through closed converter types.</summary>
public sealed partial class SourceGeneratedJsonTest
{
    private static readonly JsonSerializerOptions SourceGeneratedOnly = MonadContext.Default.Options;

    [Fact]
    public void SerializesAllMonadsThroughTheContext()
    {
        var order = new Order(
            Note: "fragile",
            Discount: Option<int>.None,
            Customer: Either<string, int>.Right(42),
            Total: Result.Ok(99));

        var json = JsonSerializer.Serialize(order, MonadContext.Default.Order);

        Assert.Equal("""{"Note":"fragile","Discount":null,"Customer":{"Right":42},"Total":{"Ok":99}}""", json);
    }

    [Fact]
    public void RoundTripsAllMonadsThroughTheContext()
    {
        var order = new Order(
            Note: "fragile",
            Discount: 10,
            Customer: Either<string, int>.Left("guest"),
            Total: Result<int>.Error(new InvalidOperationException("boom")));

        var roundTripped = JsonSerializer.Deserialize(JsonSerializer.Serialize(order, MonadContext.Default.Order), MonadContext.Default.Order)!;

        Assert.Some(10, roundTripped.Discount);
        Assert.Left("guest", roundTripped.Customer);
        Assert.Equal("System.InvalidOperationException", Assert.Error<DeserializedException, int>(roundTripped.Total).TypeName);
    }

    [Fact]
    public void WorksWithOptionsThatOnlyKnowTheContext()
    {
        Assert.Equal("""{"Ok":5}""", JsonSerializer.Serialize(Result.Ok(5), SourceGeneratedOnly));
        Assert.Some(5, JsonSerializer.Deserialize<Option<int>>("5", SourceGeneratedOnly));
    }

    [Fact]
    public void RoundTripsValidationAndNonEmptyThroughTheContext()
    {
        var booking = new Booking(Seats: Validation<string, int>.Invalid(NonEmpty.Create("sold out", "too many")), Guests: NonEmpty.Create("Ann", "Bob"));

        var json = JsonSerializer.Serialize(booking, MonadContext.Default.Booking);

        Assert.Equal("""{"Seats":{"Invalid":["sold out","too many"]},"Guests":["Ann","Bob"]}""", json);
        Assert.Equal(booking, JsonSerializer.Deserialize(json, MonadContext.Default.Booking));
    }

    internal sealed record Order(string Note, Option<int> Discount, Either<string, int> Customer, Result<int> Total);

    internal sealed record Booking(Validation<string, int> Seats, NonEmpty<string> Guests);

#if !JSON_CONVERTER_OPEN_GENERIC
    // Below .NET 11 the monads carry no converter; closed converter types keep the context free of runtime generics.
    [JsonSourceGenerationOptions(Converters = [typeof(OptionJsonConverter<int>), typeof(EitherJsonConverter<string, int>), typeof(ResultJsonConverter<int>), typeof(ValidationJsonConverter<string, int>), typeof(NonEmptyJsonConverter<string>)])]
#endif
    [JsonSerializable(typeof(Order))]
    [JsonSerializable(typeof(Booking))]
    [JsonSerializable(typeof(Option<int>))]
    [JsonSerializable(typeof(Result<int>))]
    [JsonSerializable(typeof(int))]
    [JsonSerializable(typeof(string))]
    internal sealed partial class MonadContext : JsonSerializerContext;
}
#endif
