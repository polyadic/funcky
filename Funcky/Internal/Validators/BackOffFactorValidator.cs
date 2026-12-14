using System.Runtime.CompilerServices;

namespace Funcky.Internal.Validators;

internal static class BackOffFactorValidator
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Validate(double factor)
        => factor >= 1 && !double.IsInfinity(factor)
            ? factor
            : throw new ArgumentOutOfRangeException(nameof(factor), factor, "The factor must be a finite number of at least 1");
}
