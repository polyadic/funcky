namespace Funcky.Monads;

/// <summary>Stands in for the exception of an error <see cref="Result{TValidResult}"/> that was read from JSON.</summary>
/// <remarks>JSON only carries the type name and the message of the original exception. Creating an instance of a type named in
/// the input would let the input choose which code runs, so the original type is never instantiated; this exception keeps its name instead.
/// Writing a result that holds it writes <see cref="TypeName"/> again, so a value survives any number of round trips.</remarks>
public sealed class DeserializedException : Exception
{
    public DeserializedException(string typeName, string message)
        : base(message)
    {
        TypeName = typeName;
    }

    /// <summary>The full name of the type of the exception that was serialized, for example <c>System.InvalidOperationException</c>.</summary>
    public string TypeName { get; }
}
