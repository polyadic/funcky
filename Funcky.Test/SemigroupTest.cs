#if STATIC_ABSTRACT_MEMBERS
using FsCheck;
using FsCheck.Fluent;
using Funcky.FsCheck;
using Funcky.Test.TestUtilities;

namespace Funcky.Test;

public sealed class SemigroupTest
{
    [FunckyProperty]
    public Property NonEmptyCombineIsAssociative(NonEmpty<int> a, NonEmpty<int> b, NonEmpty<int> c)
        => IsAssociative(a, b, c);

    [Fact]
    public void UnitIsAMonoid()
    {
        Assert.Equal(Unit.Value, Unit.Value.Combine(Unit.Value));
        Assert.Equal(Unit.Value, Empty<Unit>());
    }

    [FunckyProperty]
    public Property TestMonoidCombineIsAssociative(int a, int b, int c)
        => IsAssociative(new Total(a), new Total(b), new Total(c));

    [FunckyProperty]
    public Property TestMonoidEmptyIsTheIdentity(int a)
        => HasIdentity(new Total(a));

    [FunckyProperty]
    public Property OptionCombineIsAssociative(Option<NonEmpty<int>> a, Option<NonEmpty<int>> b, Option<NonEmpty<int>> c)
        => CheckAssert.Equal(a.Combine(b).Combine(c), a.Combine(b.Combine(c)));

    [FunckyProperty]
    public Property NoneIsTheIdentityOfOptionCombine(Option<NonEmpty<int>> a)
        => (Option<NonEmpty<int>>.None.Combine(a) == a && a.Combine(Option<NonEmpty<int>>.None) == a).ToProperty();

    [Fact]
    public void CombiningNonEmptySequencesConcatenatesThem()
        => Assert.Equal(NonEmpty.Create(1, 2, 3), NonEmpty.Create(1, 2).Combine(NonEmpty.Create(3)));

    [Fact]
    public void OptionCombineCombinesTwoValuesAndKeepsASingleOne()
    {
        var one = Option.Some(new Total(1));
        var two = Option.Some(new Total(2));

        Assert.Some(new Total(3), one.Combine(two));
        Assert.Some(new Total(1), one.Combine(Option<Total>.None));
        Assert.Some(new Total(2), Option<Total>.None.Combine(two));
        Assert.None(Option<Total>.None.Combine(Option<Total>.None));
    }

    [Fact]
    public void FoldCombinesAllValuesFromLeftToRight()
        => Assert.Equal(new Total(6), new[] { new Total(1), new Total(2), new Total(3) }.Fold());

    [Fact]
    public void FoldOfAnEmptySequenceIsTheEmptyValue()
        => Assert.Equal(new Total(0), Enumerable.Empty<Total>().Fold());

    [Fact]
    public void FoldOfANonEmptySequenceNeedsNoEmptyValue()
        => Assert.Equal(NonEmpty.Create(1, 2, 3, 4), NonEmpty.Create(NonEmpty.Create(1), NonEmpty.Create(2, 3), NonEmpty.Create(4)).Fold());

    [Fact]
    public void FoldOfOptionsSkipsTheEmptyOnes()
    {
        Assert.Some(new Total(4), new[] { Option.Some(new Total(1)), Option<Total>.None, Option.Some(new Total(3)) }.Fold());
        Assert.None(new[] { Option<Total>.None }.Fold());
    }

    [FunckyProperty]
    public Property FoldAgreesWithCombiningOneByOne(NonEmpty<NonEmpty<int>> sequences)
        => CheckAssert.Equal(sequences.Aggregate((left, right) => left.Combine(right)), sequences.Fold());

    private static Property IsAssociative<T>(T a, T b, T c)
        where T : ISemigroup<T>, IEquatable<T>
        => CheckAssert.Equal(a.Combine(b).Combine(c), a.Combine(b.Combine(c)));

    private static Property HasIdentity<T>(T a)
        where T : IMonoid<T>, IEquatable<T>
        => (T.Empty.Combine(a).Equals(a) && a.Combine(T.Empty).Equals(a)).ToProperty();

    private static T Empty<T>()
        where T : IMonoid<T>
        => T.Empty;

    private sealed record Total(int Value) : IMonoid<Total>
    {
        public static Total Empty => new(0);

        public static Total Combine(Total left, Total right) => new(left.Value + right.Value);
    }
}
#endif
