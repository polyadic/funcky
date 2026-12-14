using System.Collections.Immutable;

namespace Funcky.Extensions;

public static partial class EnumerableExtensions
{
    extension<TError, TSource>(IEnumerable<Validation<TError, TSource>> source)
        where TError : notnull
        where TSource : notnull
    {
        /// <summary>Turns a sequence of validations into one validation of all valid values. Unlike <c>Sequence</c> on eithers it does not
        /// stop at the first invalid element: the result has the errors of all of them, in order.</summary>
        [Pure]
        public Validation<TError, IReadOnlyList<TSource>> Sequence()
        {
            var values = ImmutableArray.CreateBuilder<TSource>();
            var errors = ImmutableArray.CreateBuilder<TError>();

            // Once an element is invalid, no valid value can be returned: drop the ones collected so far and ignore later ones,
            // so that a long sequence does not keep all of them alive just to collect the remaining errors.
            var addValue = (TSource value) =>
            {
                if (errors.Count == 0)
                {
                    values.Add(value);
                }
            };
            var addErrors = (NonEmpty<TError> newErrors) =>
            {
                if (values.Capacity > 0)
                {
                    values.Clear();
                    values.Capacity = 0;
                }

                errors.AddRange(newErrors);
            };

            foreach (var validation in source)
            {
                validation.Switch(invalid: addErrors, valid: addValue);
            }

            return errors.Count == 0
                ? Validation<TError, IReadOnlyList<TSource>>.Valid(values.ToImmutable())
                : Validation<TError, IReadOnlyList<TSource>>.Invalid(NonEmpty.Create(errors[0], errors.Skip(1)));
        }
    }

    /// <summary>Validates every element and returns all valid values, or the errors of all invalid elements, in order.</summary>
    [Pure]
    public static Validation<TError, IReadOnlyList<TValid>> Traverse<TSource, TError, TValid>(
        this IEnumerable<TSource> source,
        Func<TSource, Validation<TError, TValid>> selector)
        where TError : notnull
        where TValid : notnull
        => source.Select(selector).Sequence();
}
