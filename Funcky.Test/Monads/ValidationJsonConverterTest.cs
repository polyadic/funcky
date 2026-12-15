using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Funcky.Test.Monads;

public sealed class ValidationJsonConverterTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;
    private static readonly JsonSerializerOptions WebOptions = JsonTestOptions.Web;

    [Fact]
    public void SerializesValidAsObjectWithValidProperty()
        => Assert.Equal("""{"Valid":5}""", JsonSerializer.Serialize(Validation<string, int>.Valid(5), Options));

    [Fact]
    public void SerializesInvalidAsObjectWithAnArrayOfAllErrors()
    {
        Assert.Equal("""{"Invalid":["too large"]}""", JsonSerializer.Serialize(Validation<string, int>.Invalid("too large"), Options));
        Assert.Equal(
            """{"Invalid":["too large","not even"]}""",
            JsonSerializer.Serialize(Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even")), Options));
    }

    [Fact]
    public void PropertyNamesFollowTheNamingPolicy()
    {
        Assert.Equal("""{"valid":5}""", JsonSerializer.Serialize(Validation<string, int>.Valid(5), WebOptions));
        Assert.Equal("""{"invalid":["too large"]}""", JsonSerializer.Serialize(Validation<string, int>.Invalid("too large"), WebOptions));
    }

    [Fact]
    public void SerializesTheErrorsWithTheirOwnContract()
    {
        var json = JsonSerializer.Serialize(Validation<FieldError, int>.Invalid(new FieldError("Quantity", "must be positive")), WebOptions);
        Assert.Equal("""{"invalid":[{"field":"Quantity","message":"must be positive"}]}""", json);
    }

    [Fact]
    public void RoundTripsBothCases()
    {
        var valid = Validation<string, int>.Valid(5);
        var invalid = Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even"));

        Assert.Equal(valid, JsonSerializer.Deserialize<Validation<string, int>>(JsonSerializer.Serialize(valid, Options), Options));
        Assert.Equal(invalid, JsonSerializer.Deserialize<Validation<string, int>>(JsonSerializer.Serialize(invalid, Options), Options));
    }

    [Fact]
    public void DeserializesWhenNested()
    {
        var order = JsonSerializer.Deserialize<OrderCheck>("""{"Id":"A1","Result":{"Invalid":["sold out"]}}""", Options);
        Assert.Equal(new OrderCheck("A1", Validation<string, int>.Invalid("sold out")), order);
    }

    [Fact]
    public void PropertyNamesHonourCaseInsensitivity()
        => Assert.Equal(Validation<string, int>.Valid(5), JsonSerializer.Deserialize<Validation<string, int>>("""{"VALID":5}""", WebOptions));

    [Theory]
    [InlineData("5")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Left":5}""")]
    [InlineData("""{"Valid":5,"Invalid":["x"]}""")]
    [InlineData("""{"Valid":null}""")]
    [InlineData("""{"Invalid":[]}""")]
    [InlineData("""{"Invalid":"too large"}""")]
    [InlineData("""{"Invalid":["too large",null]}""")]
    public void RejectsJsonThatIsNotExactlyOneCase(string json)
        => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Validation<string, int>>(json, Options));

    [Fact]
    [SuppressMessage("Funcky", "λ1009:Do not use default to instantiate this type", Justification = "Intentionally creating an invalid instance.")]
    public void SerializingADefaultValueThrows()
        => Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(default(Validation<string, int>), Options));

    [Fact]
    public void RegisteringTheFactoryGivesTheSameFormat()
    {
        var options = new JsonSerializerOptions { Converters = { new ValidationJsonConverter() } };
        Assert.Equal("""{"Valid":5}""", JsonSerializer.Serialize(Validation<string, int>.Valid(5), options));
        Assert.Equal(Validation<string, int>.Invalid("too large"), JsonSerializer.Deserialize<Validation<string, int>>("""{"Invalid":["too large"]}""", options));
    }

    [Fact]
    public void TheOptionsNumberHandlingAppliesToTheErrors()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.WriteAsString });
        Assert.Equal("""{"Invalid":["1","2"]}""", JsonSerializer.Serialize(Validation<int, string>.Invalid(NonEmpty.Create(1, 2)), options));
    }

    [Fact]
    public void PreservingReferencesIsRejected()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve });

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(Validation<string, FieldError>.Valid(new FieldError("Quantity", "ok")), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Deserialize<Validation<string, int>>("""{"Valid":5}""", options));
    }

    private sealed record FieldError(string Field, string Message);

    private sealed record OrderCheck(string Id, Validation<string, int> Result);
}
