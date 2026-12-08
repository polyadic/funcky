using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Funcky.Test.Monads;

public sealed class ResultJsonConverterTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;
    private static readonly JsonSerializerOptions WebOptions = JsonTestOptions.Web;

    [Fact]
    public void SerializesOkAsObjectWithOkProperty()
    {
        var json = JsonSerializer.Serialize(Result.Ok(5), Options);
        Assert.Equal("""{"Ok":5}""", json);
    }

    [Fact]
    public void SerializesErrorWithTypeAndMessage()
    {
        var json = JsonSerializer.Serialize(Result<int>.Error(new InvalidOperationException("boom")), Options);
        Assert.Equal("""{"Error":{"Type":"System.InvalidOperationException","Message":"boom"}}""", json);
    }

    [Fact]
    public void PropertyNamesFollowTheNamingPolicy()
    {
        Assert.Equal("""{"ok":5}""", JsonSerializer.Serialize(Result.Ok(5), WebOptions));
        Assert.Equal(
            """{"error":{"type":"System.InvalidOperationException","message":"boom"}}""",
            JsonSerializer.Serialize(Result<int>.Error(new InvalidOperationException("boom")), WebOptions));
    }

    [Fact]
    public void SerializesWhenNested()
    {
        var json = JsonSerializer.Serialize(new Response("id", Result.Ok(42)), Options);
        Assert.Equal("""{"Key":"id","Value":{"Ok":42}}""", json);
    }

    [Fact]
    public void DeserializesOk()
    {
        Assert.Ok(5, JsonSerializer.Deserialize<Result<int>>("""{"Ok":5}""", Options));
    }

    [Fact]
    public void DeserializesErrorAsDeserializedException()
    {
        var result = JsonSerializer.Deserialize<Result<int>>("""{"Error":{"Type":"System.InvalidOperationException","Message":"boom"}}""", Options);

        var error = Assert.Error<DeserializedException, int>(result);
        Assert.Equal("System.InvalidOperationException", error.TypeName);
        Assert.Equal("boom", error.Message);
    }

    [Fact]
    public void RoundTripKeepsTheOriginalTypeName()
    {
        var once = JsonSerializer.Serialize(Result<int>.Error(new ArgumentException("bad")), Options);
        var twice = JsonSerializer.Serialize(JsonSerializer.Deserialize<Result<int>>(once, Options), Options);
        Assert.Equal(once, twice);
    }

    [Fact]
    public void IgnoresUnknownPropertiesOfTheError()
    {
        var result = JsonSerializer.Deserialize<Result<int>>("""{"Error":{"Code":7,"Type":"Custom","Details":{"a":[1]},"Message":"boom"}}""", Options);

        var error = Assert.Error<DeserializedException, int>(result);
        Assert.Equal("Custom", error.TypeName);
    }

    [Fact]
    public void PropertyNamesHonourCaseInsensitivity()
    {
        var result = JsonSerializer.Deserialize<Result<int>>("""{"ERROR":{"TYPE":"Custom","MESSAGE":"boom"}}""", WebOptions);
        Assert.Equal("boom", Assert.Error<DeserializedException, int>(result).Message);
    }

    [Theory]
    [InlineData("5")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Value":5}""")]
    [InlineData("""{"Ok":5,"Error":{"Type":"Custom","Message":"boom"}}""")]
    [InlineData("""{"Ok":null}""")]
    [InlineData("""{"Error":"boom"}""")]
    [InlineData("""{"Error":{"Message":"boom"}}""")]
    [InlineData("""{"Error":{"Type":"Custom"}}""")]
    [InlineData("""{"Error":{"Type":5,"Message":"boom"}}""")]
    public void RejectsJsonThatIsNotExactlyOneCase(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Result<int>>(json, Options));
    }

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void SerializingADefaultValueThrows()
    {
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(default(Result<int>), Options));
    }

    [Fact]
    public void RegisteringTheFactoryGivesTheSameFormat()
    {
        var options = new JsonSerializerOptions { Converters = { new ResultJsonConverter() } };
        Assert.Equal("""{"Ok":5}""", JsonSerializer.Serialize(Result.Ok(5), options));
        Assert.Ok(5, JsonSerializer.Deserialize<Result<int>>("""{"Ok":5}""", options));
    }

    private sealed record Response(string Key, Result<int> Value);
}
