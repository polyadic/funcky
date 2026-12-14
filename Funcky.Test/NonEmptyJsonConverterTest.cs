using System.Text.Json;
using Funcky.Test.Monads;

namespace Funcky.Test;

public sealed class NonEmptyJsonConverterTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;

    [Fact]
    public void SerializesAsAnArray()
        => Assert.Equal("""[1,2,3]""", JsonSerializer.Serialize(NonEmpty.Create(1, 2, 3), Options));

    [Fact]
    public void RoundTrips()
    {
        var values = NonEmpty.Create("a", "b");
        Assert.Equal(values, JsonSerializer.Deserialize<NonEmpty<string>>(JsonSerializer.Serialize(values, Options), Options));
    }

    [Fact]
    public void DeserializesASingleElement()
        => Assert.Equal(NonEmpty.Create(7), JsonSerializer.Deserialize<NonEmpty<int>>("[7]", Options));

    [Fact]
    public void SerializesTheElementsWithTheirOwnContract()
    {
        var json = JsonSerializer.Serialize(NonEmpty.Create(new Guest("Ann")), JsonTestOptions.Web);
        Assert.Equal("""[{"name":"Ann"}]""", json);
    }

    [Fact]
    public void DeserializesWhenNested()
    {
        var party = JsonSerializer.Deserialize<Party>("""{"Host":"Ann","Guests":["Bob","Cid"]}""", Options)!;
        Assert.Equal(["Bob", "Cid"], party.Guests);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("{}")]
    [InlineData("""["a",null]""")]
    public void RejectsJsonThatIsNotAnArrayWithAtLeastOneElement(string json)
        => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<NonEmpty<string>>(json, Options));

    // Like any other reference type (List<T>, arrays): System.Text.Json does not call a converter for null, so a NonEmpty<T>?
    // property can be null. JsonSerializerOptions.RespectNullableAnnotations rejects it where the type says it cannot be.
    [Fact]
    public void JsonNullIsANullReference()
        => Assert.Null(JsonSerializer.Deserialize<NonEmpty<string>>("null", Options));

    [Fact]
    public void RegisteringTheFactoryGivesTheSameFormat()
    {
        var options = new JsonSerializerOptions { Converters = { new NonEmptyJsonConverter() } };
        Assert.Equal("""[1,2]""", JsonSerializer.Serialize(NonEmpty.Create(1, 2), options));
        Assert.Equal(NonEmpty.Create(1, 2), JsonSerializer.Deserialize<NonEmpty<int>>("[1,2]", options));
    }

    private sealed record Guest(string Name);

    private sealed record Party(string Host, NonEmpty<string> Guests);
}
