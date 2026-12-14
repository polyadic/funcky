namespace Funcky.Xunit.Test;

/// <summary>The build targets of Funcky.Xunit.v3 register the serializers in every xunit.v3 test project.
/// This project references no Microsoft.NET.Test.Sdk, so only xunit.v3's own properties mark it as a test project.</summary>
public sealed class SerializerRegistrationTest
{
    [Theory]
    [InlineData(typeof(RegisterOptionSerializerAttribute))]
    [InlineData(typeof(RegisterEitherSerializerAttribute))]
    [InlineData(typeof(RegisterValidationSerializerAttribute))]
    [InlineData(typeof(RegisterUnitSerializerAttribute))]
    public void TheBuildTargetsRegisterTheSerializer(Type attributeType)
        => Assert.True(Attribute.IsDefined(typeof(SerializerRegistrationTest).Assembly, attributeType));
}
