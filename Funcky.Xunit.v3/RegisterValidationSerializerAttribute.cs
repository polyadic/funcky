using System.ComponentModel;
using Funcky.Xunit.Serializers;
using Xunit.Sdk;

namespace Funcky.Xunit;

[AttributeUsage(AttributeTargets.Assembly)]
[EditorBrowsable(EditorBrowsableState.Advanced)]
public sealed class RegisterValidationSerializerAttribute : Attribute, IRegisterXunitSerializerAttribute
{
    Type IRegisterXunitSerializerAttribute.SerializerType => typeof(ValidationSerializer);

    Type[] IRegisterXunitSerializerAttribute.SupportedTypesForSerialization => [typeof(IValidation)];
}
