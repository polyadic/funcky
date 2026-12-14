#if STATIC_ABSTRACT_MEMBERS
namespace Funcky;

public static class SemigroupExtensions
{
    extension<TSelf>(TSelf left)
        where TSelf : ISemigroup<TSelf>
    {
        /// <summary>Combines this value with <paramref name="right"/> through <see cref="ISemigroup{TSelf}.Combine"/>.</summary>
        [Pure]
        public TSelf Combine(TSelf right) => TSelf.Combine(left, right);
    }
}
#endif
