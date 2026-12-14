using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Xunit.Sdk;
using static Funcky.Discard;

namespace Funcky.Xunit.Serializers;

internal sealed class ValidationSerializer : IXunitSerializer
{
    private static readonly MethodInfo GenericDeserialize
        = typeof(ValidationSerializer).GetMethod(nameof(Deserialize), BindingFlags.Static | BindingFlags.NonPublic)
          ?? throw new MissingMethodException("Generic deserialize method not found");

    private static readonly MethodInfo GenericIsSerializable
        = typeof(ValidationSerializer).GetMethod(nameof(IsSerializable), BindingFlags.Static | BindingFlags.NonPublic)
          ?? throw new MissingMethodException("Generic IsSerializable method not found");

    private static readonly MethodInfo GenericSerialize
        = typeof(ValidationSerializer).GetMethod(nameof(Serialize), BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingMethodException("Generic serialize method not found");

    public object Deserialize(Type type, string serializedValue)
    {
        var (errorType, validType) = GetErrorAndValidTypeOrThrow(type);
        return GenericDeserialize.MakeGenericMethod(errorType, validType).Invoke(null, [serializedValue])!;
    }

    public bool IsSerializable(Type type, object? value, [NotNullWhen(false)] out string? failureReason)
    {
        failureReason = string.Empty;
        return GetErrorAndValidType(type) is [var (errorType, validType)]
            && (bool)GenericIsSerializable.MakeGenericMethod(errorType, validType).Invoke(null, [errorType, validType, value])!;
    }

    public string Serialize(object value)
    {
        var (errorType, validType) = GetErrorAndValidTypeOrThrow(value.GetType());
        return (string)GenericSerialize.MakeGenericMethod(errorType, validType).Invoke(null, [value])!;
    }

    private static (Type Error, Type Valid) GetErrorAndValidTypeOrThrow(Type validationType)
        => GetErrorAndValidType(validationType).GetOrElse(() => throw new InvalidOperationException($"{validationType} is not a Validation<TError, TValid>"));

    private static Option<(Type Error, Type Valid)> GetErrorAndValidType(Type validationType)
        => validationType.IsGenericType && validationType.GetGenericTypeDefinition() == typeof(Validation<,>)
            ? (validationType.GenericTypeArguments[0], validationType.GenericTypeArguments[1])
            : Option<(Type, Type)>.None;

    // The errors are serialized as an array, which xunit supports for every serializable element type.
    private static object Deserialize<TError, TValid>(string serializedValue)
        where TError : notnull
        where TValid : notnull
        => __ switch
        {
            _ when serializedValue.StripPrefix(Tag.Valid) is [var rest]
                => Validation<TError, TValid>.Valid(SerializationHelper.Instance.Deserialize<TValid>(rest)!),
            _ when serializedValue.StripPrefix(Tag.Invalid) is [var rest]
                && SerializationHelper.Instance.Deserialize<TError[]>(rest) is { Length: > 0 } errors
                => Validation<TError, TValid>.Invalid(NonEmpty.Create(errors[0], errors.Skip(1))),
            _ => throw new FormatException($"'{serializedValue}' is not a valid validation value"),
        };

    private static bool IsSerializable<TError, TValid>(Type errorType, Type validType, object? value)
        where TError : notnull
        where TValid : notnull
    {
        var validation = (Validation<TError, TValid>)(value ?? throw new InvalidOperationException("Validation cannot be null"));
        return validation.Match(
            invalid: errors => SerializationHelper.Instance.IsSerializable(errors.ToArray(), errorType.MakeArrayType()),
            valid: valid => SerializationHelper.Instance.IsSerializable(valid, validType));
    }

    private static string Serialize<TError, TValid>(object obj)
        where TError : notnull
        where TValid : notnull
    {
        var validation = (Validation<TError, TValid>)obj;
        return validation.Match(
            invalid: errors => $"{Tag.Invalid}{SerializationHelper.Instance.Serialize(errors.ToArray())}",
            valid: valid => $"{Tag.Valid}{SerializationHelper.Instance.Serialize(valid)}");
    }

    private static class Tag
    {
        public const string Valid = "V:";
        public const string Invalid = "I:";
    }
}
