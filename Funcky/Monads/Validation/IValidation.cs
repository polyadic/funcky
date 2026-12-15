using System.ComponentModel;

namespace Funcky.Monads;

/// <summary>Marker interface implemented for <see cref="Validation{TError,TValid}"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public interface IValidation
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    internal void InternalImplementationOnly();
}
