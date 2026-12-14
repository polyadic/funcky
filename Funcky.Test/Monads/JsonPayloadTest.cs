using System.Text.Json;
using System.Text.Json.Serialization;
using Funcky.Test.TestUtilities;

namespace Funcky.Test.Monads;

/// <summary>How the converters of Option, Result and Either write their payload (#1116): without a stream flush per payload, with the
/// options' number handling, and without broken reference metadata.</summary>
public sealed class JsonPayloadTest
{
    private static readonly JsonSerializerOptions Options = JsonTestOptions.Default;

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

    private sealed record Person(string Name);

    private sealed record Team(Option<Person> Lead);
}
