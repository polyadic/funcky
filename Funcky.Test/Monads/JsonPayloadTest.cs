using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Test.TestUtilities;

namespace Funcky.Test.Monads;

/// <summary>How the converters of Option, Result and Either write their payload (#1116): without a stream flush per payload, with the
/// options' number handling, and without broken reference metadata.</summary>
public sealed class JsonPayloadTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;

    // The netstandard assets have no contract metadata to tell which payloads the converter can write directly, so they keep the
    // serializer's path, and its flush, for every payload.
#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
    [Fact]
    public void ManyOptionsFlushAStreamAsOftenAsOne()
        => Assert.Equal(
            Flushes(new List<Option<int>> { Option.Some(1) }),
            Flushes(Enumerable.Range(1, 100).Select(Option.Some).ToList()));

    [Fact]
    public void ManyEithersAndResultsFlushAStreamAsOftenAsOne()
    {
        Assert.Equal(
            Flushes(new List<Either<string, Person>> { Either<string, Person>.Right(new Person("Ann")) }),
            Flushes(Enumerable.Range(1, 100).Select(index => Either<string, Person>.Right(new Person($"Ann {index}"))).ToList()));
        Assert.Equal(
            Flushes(new List<Result<int>> { Result.Ok(1) }),
            Flushes(Enumerable.Range(1, 100).Select(Result.Ok).ToList()));
    }
#endif

    [Fact]
    public void TheOptionsNumberHandlingAppliesToThePayload()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { NumberHandling = JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString });

        Assert.Equal("\"5\"", JsonSerializer.Serialize(Option.Some(5), options));
        Assert.Equal("""{"Right":"5"}""", JsonSerializer.Serialize(Either<string, int>.Right(5), options));
        Assert.Some(5, JsonSerializer.Deserialize<Option<int>>("\"5\"", options));
    }

    [Fact]
    public void PreservingReferencesIsRejectedForAPayloadThatWouldCarryReferenceMetadata()
    {
        var options = Preserving();

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(new Team(Option.Some(new Person("Ann"))), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(Either<Person, int>.Right(1), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(Result.Ok(new Person("Ann")), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Deserialize<Option<Person>>("""{"Name":"Ann"}""", options));
    }

    [Fact]
    public void PreservingReferencesKeepsWorkingForPayloadsWithoutReferenceMetadata()
    {
        var options = Preserving();

        Assert.Equal("5", JsonSerializer.Serialize(Option.Some(5), options));
        Assert.Equal("\"text\"", JsonSerializer.Serialize(Option.Some("text"), options));
        Assert.Equal("""{"Left":"oops"}""", JsonSerializer.Serialize(Either<string, int>.Left("oops"), options));
        Assert.Some(5, JsonSerializer.Deserialize<Option<int>>("5", options));
    }

    [Fact]
    public void AnObjectPayloadIsWrittenAsItsRuntimeType()
    {
        Assert.Equal("5", JsonSerializer.Serialize(Option.Some<object>(5), Options));
        Assert.Equal("\"text\"", JsonSerializer.Serialize(Option.Some<object>("text"), Options));
        Assert.Equal("""{"Right":{"Name":"Ann"}}""", JsonSerializer.Serialize(Either<string, object>.Right(new Person("Ann")), Options));
        Assert.Equal("""{"Ok":{"Name":"Ann"}}""", JsonSerializer.Serialize(Result.Ok<object>(new Person("Ann")), Options));
    }

#if JSON_SERIALIZER_OPTIONS_TRY_GET_TYPE_INFO
    [Fact]
    public void ReadingFlagsOfTheNumberHandlingKeepTheFastPath()
    {
        var web = JsonTestOptions.Web;
        Assert.Equal(
            StreamFlushes.Count(writer => JsonSerializer.Serialize(writer, new List<Option<int>> { Option.Some(1) }, web)),
            StreamFlushes.Count(writer => JsonSerializer.Serialize(writer, Enumerable.Range(1, 100).Select(Option.Some).ToList(), web)));
    }
#endif

    [Fact]
    public void PreservingReferencesIsRejectedForObjectAndForStructsWithMembers()
    {
        var options = Preserving();

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(Option.Some<object>(new Person("Ann")), options));
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(Option.Some(new Box(new Person("Ann"))), options));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void TheNumberHandlingOfThePayloadsContractApplies()
    {
        var resolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(typeInfo =>
        {
            if (typeInfo.Type == typeof(int))
            {
                typeInfo.NumberHandling = JsonNumberHandling.WriteAsString;
            }
        });
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { TypeInfoResolver = resolver });

        Assert.Equal(JsonSerializer.Serialize(5, options), JsonSerializer.Serialize(Option.Some(5), options));
        Assert.Equal("\"5\"", JsonSerializer.Serialize(Option.Some(5), options));
    }

    [Fact]
    public void APolymorphicPayloadKeepsItsDiscriminator()
        => Assert.Equal("""{"$type":"dog","Name":"Rex"}""", JsonSerializer.Serialize(Option.Some<Animal>(new Dog("Rex")), Options));
#endif

#if NET6_0_OR_GREATER
    [Fact]
    public void IgnoringCyclesIsAllowed()
    {
        var options = JsonTestOptions.WithConverters(new JsonSerializerOptions { ReferenceHandler = ReferenceHandler.IgnoreCycles });

        Assert.Equal("""{"Name":"Ann"}""", JsonSerializer.Serialize(Option.Some(new Person("Ann")), options));
    }
#endif

    private static JsonSerializerOptions Preserving()
        => JsonTestOptions.WithConverters(new JsonSerializerOptions { ReferenceHandler = ReferenceHandler.Preserve });

    private static int Flushes<T>(T value)
        => StreamFlushes.Count(writer => JsonSerializer.Serialize(writer, value, Options));

    private readonly record struct Box(Person Value);

    private sealed record Person(string Name);

    private sealed record Team(Option<Person> Lead);

#if NET8_0_OR_GREATER
    [JsonPolymorphic]
    [JsonDerivedType(typeof(Dog), "dog")]
    private abstract record Animal;

    private sealed record Dog(string Name) : Animal;
#endif
}
