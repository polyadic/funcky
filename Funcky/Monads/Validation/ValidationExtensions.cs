namespace Funcky.Monads;

public static class ValidationExtensions
{
    // This Zip is an extension and not a member of Validation on purpose: its result nests the valid type one level deeper,
    // so as a member of the generic struct Native AOT would compile it again for every result type, endlessly (IL3054).
    extension<TError, TValid>(Validation<TError, TValid> validation)
        where TError : notnull
        where TValid : notnull
    {
        /// <summary>Combines this validation with an independent one. The result is valid when both are; otherwise it has the errors of
        /// both, this validation's first.</summary>
        [Pure]
        public Validation<TError, (TValid First, TOther Second)> Zip<TOther>(Validation<TError, TOther> other)
            where TOther : notnull
            => validation.Zip(other, static (valid, otherValid) => (valid, otherValid));
    }
}
