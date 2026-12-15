using Funcky.Xunit.Serializers;

namespace Funcky.Xunit.Test;

public sealed class ValidationSerializerTest
{
    private static readonly ValidationSerializer Serializer = new();

    [Theory]
    [MemberData(nameof(ValidationProvider))]
    public void RoundtripsValidationValues(IValidation validation)
    {
        Assert.True(Serializer.IsSerializable(validation.GetType(), validation, out _));
        var serialized = Serializer.Serialize(validation);
        var deserialized = Serializer.Deserialize(validation.GetType(), serialized);
        Assert.Equal(validation, deserialized);
    }

    public static TheoryData<IValidation> ValidationProvider()
        => new((IEnumerable<IValidation>)[
            Validation<string>.Return(10),
            Validation<string, int>.Invalid("too large"),
            Validation<string, int>.Invalid(NonEmpty.Create("too large", "not even", "negative")),
            Validation<int, string>.Invalid(NonEmpty.Create(1, 2)),
            Validation<NonSerializable, int>.Valid(42),
            Validation<int, NonSerializable>.Invalid(42),
        ]);

    [Fact]
    public void AValidationWithANonSerializableValueIsNotSerializable()
    {
        Assert.False(Serializer.IsSerializable(typeof(Validation<int, NonSerializable>), Validation<int, NonSerializable>.Valid(new NonSerializable()), out _));
        Assert.False(Serializer.IsSerializable(typeof(Validation<NonSerializable, int>), Validation<NonSerializable, int>.Invalid(new NonSerializable()), out _));
    }

    [Fact]
    public void ANullValueIsNotSerializableAndGivesAReason()
    {
        Assert.False(Serializer.IsSerializable(typeof(Validation<string, int>), null, out var reason));
        Assert.NotEmpty(reason);
    }

    [Fact]
    public void AnotherTypeIsNotSerializableAndGivesAReason()
    {
        Assert.False(Serializer.IsSerializable(typeof(Either<string, int>), Either<string, int>.Right(1), out var reason));
        Assert.NotEmpty(reason);
    }

    [Fact]
    public void NonSerializableContentGivesAReason()
    {
        Assert.False(Serializer.IsSerializable(typeof(Validation<int, NonSerializable>), Validation<int, NonSerializable>.Valid(new NonSerializable()), out var reason));
        Assert.NotEmpty(reason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("X:1")]
    public void RejectsAnUnknownFormat(string serializedValue)
    {
        // Like the other serializers, the generic implementation is called through reflection, which wraps the exception.
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(() => Serializer.Deserialize(typeof(Validation<string, int>), serializedValue));
        Assert.IsType<FormatException>(exception.InnerException);
    }

    public sealed class NonSerializable;
}
