using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Test.Monads;
using Funcky.Test.TestUtilities;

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

    [Fact]
    public void FlushesAStreamAsOftenForManyElementsAsForOne()
        => Assert.Equal(CountFlushes(NonEmpty.Create(0)), CountFlushes(NonEmpty.Create(0, Enumerable.Range(1, 99))));

    [Fact]
    public void TheOptionsNumberHandlingAppliesToTheElements()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { NumberHandling = JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString });

        Assert.Equal("""["1","2"]""", JsonSerializer.Serialize(NonEmpty.Create(1, 2), options));
        Assert.Equal(NonEmpty.Create(1, 2), JsonSerializer.Deserialize<NonEmpty<int>>("""["1","2"]""", options));
    }

    [Fact]
    public void AnElementThatReadsNullAsAValueIsKept()
        => Assert.Equal(
            NonEmpty.Create(Option.Some(1), Option<int>.None),
            JsonSerializer.Deserialize<NonEmpty<Option<int>>>("[1,null]", Options));

    [Fact]
    public void PreservingReferencesIsRejected()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { ReferenceHandler = ReferenceHandler.Preserve });

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(NonEmpty.Create(new Guest("Ann")), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Deserialize<NonEmpty<Guest>>("""[{"Name":"Ann"}]""", options));
    }

#if NET6_0_OR_GREATER
    [Fact]
    public void IgnoringCyclesIsAllowed()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { ReferenceHandler = ReferenceHandler.IgnoreCycles });

        Assert.Equal("""[{"Name":"Ann"}]""", JsonSerializer.Serialize(NonEmpty.Create(new Guest("Ann")), options));
    }
#endif

    private static int CountFlushes(NonEmpty<int> values)
        => StreamFlushes.Count(writer => JsonSerializer.Serialize(writer, values, Options));

    private sealed record Guest(string Name);

    private sealed record Party(string Host, NonEmpty<string> Guests);
}
