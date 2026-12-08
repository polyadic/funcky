using System.Text.Json;
using System.Text.Json.Serialization;

namespace Funcky.Test.Monads;

/// <summary>The payload of a monad is serialized with the serializer's own rules: nested monads and number handling.</summary>
public sealed class JsonCompositionTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;

    private static readonly JsonSerializerOptions NumbersAsStrings = JsonTestOptions.WithConverters(new JsonSerializerOptions
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString,
    });

    [Fact]
    public void AResultOfAnEmptyOptionRoundTrips()
    {
        var json = JsonSerializer.Serialize(Result.Ok(Option<int>.None), Options);

        Assert.Equal("""{"Ok":null}""", json);
        Assert.None(Assert.Ok(JsonSerializer.Deserialize<Result<Option<int>>>(json, Options)));
    }

    [Fact]
    public void AnEitherOfAnEmptyOptionRoundTrips()
    {
        var json = JsonSerializer.Serialize(Either<string, Option<int>>.Right(Option<int>.None), Options);

        Assert.Equal("""{"Right":null}""", json);
        Assert.None(Assert.Right(JsonSerializer.Deserialize<Either<string, Option<int>>>(json, Options)));
    }

    [Fact]
    public void ANullPayloadIsStillRejectedWhereTheTypeCannotRepresentIt()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Result<string>>("""{"Ok":null}""", Options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Either<string, int>>("""{"Left":null}""", Options));
    }

    [Fact]
    public void PayloadsHonourNumberHandlingWhenWriting()
    {
        Assert.Equal("""{"Ok":"5"}""", JsonSerializer.Serialize(Result.Ok(5), NumbersAsStrings));
        Assert.Equal("""{"Right":"5"}""", JsonSerializer.Serialize(Either<string, int>.Right(5), NumbersAsStrings));
        Assert.Equal("\"5\"", JsonSerializer.Serialize(Option.Some(5), NumbersAsStrings));
    }

    [Fact]
    public void PayloadsHonourNumberHandlingWhenReading()
    {
        Assert.Ok(5, JsonSerializer.Deserialize<Result<int>>("""{"Ok":"5"}""", NumbersAsStrings));
        Assert.Right(5, JsonSerializer.Deserialize<Either<string, int>>("""{"Right":"5"}""", NumbersAsStrings));
        Assert.Some(5, JsonSerializer.Deserialize<Option<int>>("\"5\"", NumbersAsStrings));
    }
}
