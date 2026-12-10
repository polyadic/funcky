using Funcky.CodeAnalysis;

namespace Funcky.Monads;

/// <summary>The failed case of a <see cref="Result{TValidResult}"/>. It lets a <c>switch</c> over a result name both cases,
/// and its exception can be matched by type right away:
/// <code>result switch { Ok&lt;int&gt;(var number) =&gt; …, Error(TimeoutException timeout) =&gt; …, Error(var exception) =&gt; … }</code></summary>
/// <remarks>An <see cref="Error"/> converts to a result of any value type, so <c>return Result.Error(exception);</c> needs no type
/// arguments. The conversion sets the stack trace of the exception like <see cref="Result{TValidResult}.Error"/> does.</remarks>
[NonDefaultable]
public readonly struct Error : IEquatable<Error>
{
    public Error(Exception exception)
    {
        if (exception is null)
        {
            throw new ArgumentNullException(nameof(exception));
        }

        Exception = exception;
    }

    public Exception Exception { get; }

    [Pure]
    public static bool operator ==(Error left, Error right) => left.Equals(right);

    [Pure]
    public static bool operator !=(Error left, Error right) => !left.Equals(right);

    public void Deconstruct(out Exception exception) => exception = Exception;

    [Pure]
    public bool Equals(Error other) => Equals(Exception, other.Exception);

    [Pure]
    public override bool Equals(object? obj) => obj is Error other && Equals(other);

    [Pure]
    public override int GetHashCode() => Exception?.GetHashCode() ?? 0;

    [Pure]
    public override string ToString() => Exception is null ? "Error()" : $"Error({Exception.GetType().FullName}: {Exception.Message})";
}
