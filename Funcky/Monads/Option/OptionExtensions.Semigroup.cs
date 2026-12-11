#if STATIC_ABSTRACT_MEMBERS
namespace Funcky.Monads;

public static partial class OptionExtensions
{
    extension<TItem>(Option<TItem> option)
        where TItem : notnull, ISemigroup<TItem>
    {
        /// <summary>Combines two optional values: two values are combined, a single value is returned as it is, and two empty options give None.</summary>
        /// <remarks>None is the empty value of this combination, so optional semigroup values form a monoid. <see cref="Option{TItem}"/> cannot implement
        /// <see cref="IMonoid{TSelf}"/> itself, because C# cannot implement an interface only for some type arguments.</remarks>
        [Pure]
        public Option<TItem> Combine(Option<TItem> other)
            => option.Match(
                none: other,
                some: left => other.Match(
                    none: option,
                    some: right => Option.Some(TItem.Combine(left, right))));
    }
}
#endif
