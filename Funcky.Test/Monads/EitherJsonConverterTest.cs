using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Funcky.Test.Monads;

public sealed class EitherJsonConverterTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;
    private static readonly JsonSerializerOptions WebOptions = JsonTestOptions.Web;

    [Fact]
    public void SerializesLeftAsObjectWithLeftProperty()
    {
        var json = JsonSerializer.Serialize(Either<string, int>.Left("oops"), Options);
        Assert.Equal("""{"Left":"oops"}""", json);
    }

    [Fact]
    public void SerializesRightAsObjectWithRightProperty()
    {
        var json = JsonSerializer.Serialize(Either<string, int>.Right(5), Options);
        Assert.Equal("""{"Right":5}""", json);
    }

    [Fact]
    public void PropertyNamesFollowTheNamingPolicy()
    {
        Assert.Equal("""{"left":"oops"}""", JsonSerializer.Serialize(Either<string, int>.Left("oops"), WebOptions));
        Assert.Equal("""{"right":5}""", JsonSerializer.Serialize(Either<string, int>.Right(5), WebOptions));
    }

    [Fact]
    public void SerializesThePayloadWithItsOwnContract()
    {
        var json = JsonSerializer.Serialize(Either<string, Person>.Right(new Person("Peter", "Pan")), WebOptions);
        Assert.Equal("""{"right":{"firstName":"Peter","lastName":"Pan"}}""", json);
    }

    [Fact]
    public void SerializesWhenNested()
    {
        var json = JsonSerializer.Serialize(new Lookup("id", Either<string, int>.Left("not found")), Options);
        Assert.Equal("""{"Key":"id","Value":{"Left":"not found"}}""", json);
    }

    [Fact]
    public void RoundTripsBothSidesOfTheSameType()
    {
        var left = Either<int, int>.Left(1);
        var right = Either<int, int>.Right(1);

        Assert.Equal(left, JsonSerializer.Deserialize<Either<int, int>>(JsonSerializer.Serialize(left, Options), Options));
        Assert.Equal(right, JsonSerializer.Deserialize<Either<int, int>>(JsonSerializer.Serialize(right, Options), Options));
    }

    [Fact]
    public void DeserializesLeftAndRight()
    {
        Assert.Left("oops", JsonSerializer.Deserialize<Either<string, int>>("""{"Left":"oops"}""", Options));
        Assert.Right(5, JsonSerializer.Deserialize<Either<string, int>>("""{"Right":5}""", Options));
    }

    [Fact]
    public void DeserializesWhenNested()
    {
        var lookup = JsonSerializer.Deserialize<Lookup>("""{"Key":"id","Value":{"Right":42}}""", Options);
        Assert.Equal(new Lookup("id", Either<string, int>.Right(42)), lookup);
    }

    [Fact]
    public void PropertyNamesAreCaseSensitiveByDefault()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Either<string, int>>("""{"right":5}""", Options));
    }

    [Fact]
    public void PropertyNamesHonourCaseInsensitivity()
    {
        Assert.Right(5, JsonSerializer.Deserialize<Either<string, int>>("""{"RIGHT":5}""", WebOptions));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"Middle":5}""")]
    [InlineData("""{"Left":"oops","Right":5}""")]
    [InlineData("""{"Left":null}""")]
    [InlineData("""{"Right":null}""")]
    public void RejectsJsonThatIsNotExactlyOneCase(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Either<string, int>>(json, Options));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void SerializingADefaultValueThrows()
    {
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(default(Either<string, int>), Options));
    }

    [Fact]
    public void RegisteringTheFactoryGivesTheSameFormat()
    {
        var options = new JsonSerializerOptions { Converters = { new EitherJsonConverter() } };
        Assert.Equal("""{"Right":5}""", JsonSerializer.Serialize(Either<string, int>.Right(5), options));
        Assert.Left("oops", JsonSerializer.Deserialize<Either<string, int>>("""{"Left":"oops"}""", options));
    }

    private sealed record Person(string FirstName, string LastName);

    private sealed record Lookup(string Key, Either<string, int> Value);
}
