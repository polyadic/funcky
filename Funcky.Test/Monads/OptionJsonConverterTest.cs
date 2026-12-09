using System.Text.Json;

namespace Funcky.Test.Monads;

public sealed class OptionJsonConverterTest
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new OptionJsonConverter() },
    };

    [Fact]
    public void SerializesNoneAsNull()
    {
        const string expectedJson = "null";
        var json = JsonSerializer.Serialize(Option<string>.None, Options);
        Assert.Equal(expectedJson, json);
    }

    [Fact]
    public void SerializesNoneAsNullWhenNested()
    {
        const string expectedJson = """{"BloodType":"B-","EmergencyContact":null}""";
        var json = JsonSerializer.Serialize(new MedicalId(bloodType: "B-", emergencyContact: Option<Person>.None), Options);
        Assert.Equal(expectedJson, json);
    }

    [Fact]
    public void SerializesInnerObjectWhenSomeIsGiven()
    {
        const string expectedJson = """{"FirstName":"Peter","LastName":"Pan"}""";
        var json = JsonSerializer.Serialize(Option.Some(new Person("Peter", "Pan")), Options);
        Assert.Equal(expectedJson, json);
    }

    [Fact]
    public void SerializesInnerObjectWhenNested()
    {
        const string expectedJson = """{"BloodType":"B-","EmergencyContact":{"FirstName":"Peter","LastName":"Pan"}}""";
        var @object = new MedicalId(bloodType: "B-", emergencyContact: new Person("Peter", "Pan"));
        var json = JsonSerializer.Serialize(@object, Options);
        Assert.Equal(expectedJson, json);
    }

    [Fact]
    public void SerializesInnerIntegerWhenSomeIsGiven()
    {
        const string expectedJson = "42";
        var json = JsonSerializer.Serialize(Option.Some(42), Options);
        Assert.Equal(expectedJson, json);
    }

    [Fact]
    public void DeserializesNoneFromNull()
    {
        const string json = "null";
        Assert.None(JsonSerializer.Deserialize<Option<string>>(json, Options));
    }

    [Fact]
    public void DeserializesSomeFromObject()
    {
        const string json = """{"FirstName":"Peter","LastName":"Pan"}""";
        var expectedObject = new Person("Peter", "Pan");
        Assert.Some(expectedObject, JsonSerializer.Deserialize<Option<Person>>(json, Options));
    }

    [Fact]
    public void DeserializesSomeFromNumber()
    {
        const string json = "42";
        const int expectedInteger = 42;
        Assert.Some(expectedInteger, JsonSerializer.Deserialize<Option<int>>(json, Options));
    }

    [Fact]
    public void DeserializesNoneFromNullWhenNested()
    {
        const string json = """{"BloodType":"B-","EmergencyContact":null}""";
        var expectedObject = new MedicalId(bloodType: "B-", emergencyContact: Option<Person>.None);
        Assert.Equal(expectedObject, JsonSerializer.Deserialize<MedicalId>(json, Options));
    }

    [Fact]
    public void DeserializesNoneForMissingProperty()
    {
        const string json = """{"BloodType":"B-"}""";
        var expectedObject = new MedicalId(bloodType: "B-", emergencyContact: Option<Person>.None);
        Assert.Equal(expectedObject, JsonSerializer.Deserialize<MedicalId>(json, Options));
    }

    [Fact]
    public void DeserializesInnerObjectWhenNested()
    {
        const string json = """{"BloodType":"B-","EmergencyContact":{"FirstName":"Peter","LastName":"Pan"}}""";
        var expectedObject = new MedicalId(bloodType: "B-", emergencyContact: new Person("Peter", "Pan"));
        Assert.Equal(expectedObject, JsonSerializer.Deserialize<MedicalId>(json, Options));
    }

    [Fact]
    public void OptionIsNotSupportedAsADictionaryKey()
    {
        // Keys are written with WriteAsPropertyName, which the converter does not implement; System.Text.Json reports that as unsupported.
        var dictionary = new Dictionary<Option<string>, int> { [Option.Some("key")] = 1 };

        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize(dictionary, Options));
    }

#if JSON_CONVERTER_OPEN_GENERIC
    [Fact]
    public void SerializesWithoutRegisteringTheConverter()
    {
        Assert.Equal("null", JsonSerializer.Serialize(Option<int>.None));
        Assert.Equal("42", JsonSerializer.Serialize(Option.Some(42)));
        Assert.Equal(
            """{"BloodType":"B-","EmergencyContact":{"FirstName":"Peter","LastName":"Pan"}}""",
            JsonSerializer.Serialize(new MedicalId(bloodType: "B-", emergencyContact: new Person("Peter", "Pan"))));
    }

    [Fact]
    public void DeserializesWithoutRegisteringTheConverter()
    {
        Assert.None(JsonSerializer.Deserialize<Option<int>>("null"));
        Assert.Some(42, JsonSerializer.Deserialize<Option<int>>("42"));
    }
#endif

    private sealed record Person
    {
        public Person(string firstName, string lastName)
        {
            FirstName = firstName;
            LastName = lastName;
        }

        public Person()
        {
        }

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;
    }

    private sealed record MedicalId
    {
        public MedicalId(string bloodType, Option<Person> emergencyContact)
        {
            BloodType = bloodType;
            EmergencyContact = emergencyContact;
        }

        public MedicalId()
        {
        }

        public string BloodType { get; set; } = null!;

        public Option<Person> EmergencyContact { get; set; }
    }
}
