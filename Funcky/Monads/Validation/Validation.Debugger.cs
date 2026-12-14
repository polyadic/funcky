using System.Diagnostics;
using static System.Diagnostics.DebuggerBrowsableState;

namespace Funcky.Monads;

[DebuggerDisplay("{" + nameof(DebuggerDisplay) + ",nq}")]
[DebuggerTypeProxy(typeof(ValidationDebugView<,>))]
public readonly partial struct Validation<TError, TValid>
{
    [DebuggerBrowsable(Never)]
    private string DebuggerDisplay => Match(
        uninitialized: static () => "default",
        invalid: static _ => "Invalid",
        valid: static _ => "Valid");
}

internal sealed class ValidationDebugView<TError, TValid>(Validation<TError, TValid> validation)
    where TError : notnull
    where TValid : notnull
{
    [DebuggerBrowsable(RootHidden)]
    public object Value => validation.Match<object>(
        uninitialized: static () => new { },
        invalid: errors => new { Errors = errors.ToArray() },
        valid: valid => new { Value = valid });
}
