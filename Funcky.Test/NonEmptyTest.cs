using FsCheck;
using FsCheck.Fluent;
using Funcky.FsCheck;
using Funcky.Test.TestUtilities;

namespace Funcky.Test;

public sealed class NonEmptyTest
{
    [Fact]
    public void CreateKeepsTheHeadFirstAndTheTailInOrder()
    {
        var numbers = NonEmpty.Create(3, 1, 4);

        Assert.Equal(3, numbers.Head);
        Assert.Equal([1, 4], numbers.Tail);
        Assert.Equal(3, numbers.Count);
        Assert.Equal([3, 1, 4], numbers);
        Assert.Equal(4, numbers[2]);
    }

    [Fact]
    public void ASingleElementHasAnEmptyTail()
    {
        var single = NonEmpty.Create("only");

        Assert.Empty(single.Tail);
        Assert.Single(single);
    }

    [Fact]
    public void CreateCopiesTheTail()
    {
        int[] tail = [1, 4];
        var fromArray = NonEmpty.Create(3, tail);
        var fromSequence = NonEmpty.Create(3, tail.AsEnumerable());

        tail[0] = 42;

        Assert.Equal([3, 1, 4], fromArray);
        Assert.Equal([3, 1, 4], fromSequence);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void AnIndexOutsideTheSequenceIsRejected(int index)
    {
        var numbers = NonEmpty.Create(3, 1, 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => numbers[index]);
    }

    [Fact]
    public void FirstAndLastAreTotal()
    {
        Assert.Equal(3, NonEmpty.Create(3, 1, 4).First());
        Assert.Equal(4, NonEmpty.Create(3, 1, 4).Last());
        Assert.Equal(7, NonEmpty.Create(7).Last());
    }

    [Fact]
    public void MinAndMaxAreTotal()
    {
        var numbers = NonEmpty.Create(3, 1, 4, 1, 5);

        Assert.Equal(1, numbers.Min());
        Assert.Equal(5, numbers.Max());
    }

    [Fact]
    public void MinByAndMaxByReturnTheFirstOfEquallyRankedElements()
    {
        var words = NonEmpty.Create("bb", "a", "c", "dd");

        Assert.Equal("a", words.MinBy(word => word.Length));
        Assert.Equal("bb", words.MaxBy(word => word.Length));
    }

    [Fact]
    public void AggregateUsesTheFirstElementAsTheSeed()
        => Assert.Equal("3-1-4", NonEmpty.Create("3", "1", "4").Aggregate((accumulator, item) => $"{accumulator}-{item}"));

    [Fact]
    public void AggregateDoesNotInvokeTheAccumulatorForASingleElement()
    {
        var accumulatorInvoked = false;

        var result = NonEmpty.Create(42).Aggregate((accumulator, item) =>
        {
            accumulatorInvoked = true;
            return accumulator + item;
        });

        Assert.Equal(42, result);
        Assert.False(accumulatorInvoked);
    }

    [Fact]
    public void SelectAndSelectManyKeepTheSequenceNonEmpty()
    {
        NonEmpty<int> doubled = NonEmpty.Create(1, 2).Select(number => number * 2);
        NonEmpty<string> pairs =
            from number in NonEmpty.Create(1, 2)
            from letter in NonEmpty.Create("a", "b")
            select $"{number}{letter}";

        Assert.Equal([2, 4], doubled);
        Assert.Equal(["1a", "1b", "2a", "2b"], pairs);
    }

    [Fact]
    public void WhereIsTheLinqOperatorBecauseItCanRemoveAllElements()
    {
        IEnumerable<int> filtered = NonEmpty.Create(1, 2, 3).Where(number => number > 3);

        Assert.Empty(filtered);
    }

    [Fact]
    public void AppendPrependAndConcatReturnANewSequence()
    {
        var numbers = NonEmpty.Create(2);

        Assert.Equal([2, 3], numbers.Append(3));
        Assert.Equal([1, 2], numbers.Prepend(1));
        Assert.Equal([2, 3, 4], numbers.Concat([3, 4]));
        Assert.Equal([2], numbers.Concat([]));
        Assert.Equal([2], numbers);
    }

    [Fact]
    public void SequencesWithEqualElementsInTheSameOrderAreEqual()
    {
        Assert.Equal(NonEmpty.Create(3, 1, 4), NonEmpty.Create(3, 1, 4));
        Assert.Equal(NonEmpty.Create(3, 1, 4).GetHashCode(), NonEmpty.Create(3, 1, 4).GetHashCode());
        Assert.True(NonEmpty.Create(3, 1, 4) == NonEmpty.Create(3, 1, 4));
        Assert.True(NonEmpty.Create(3, 1, 4) != NonEmpty.Create(3, 4, 1));
        Assert.NotEqual(NonEmpty.Create(3, 1), NonEmpty.Create(3, 1, 4));
        Assert.False(NonEmpty.Create(3) == null);
    }

    [Fact]
    public void ToNonEmptyOrNoneReturnsNoneForAnEmptySequence()
        => Assert.None(Enumerable.Empty<int>().ToNonEmptyOrNone());

    [Fact]
    public void ToNonEmptyOrNoneCopiesANonEmptySequence()
        => Assert.Some(NonEmpty.Create(3, 1, 4), new List<int> { 3, 1, 4 }.ToNonEmptyOrNone());

    [Fact]
    public void ToNonEmptyOrNoneReturnsANonEmptySequenceAsItIs()
    {
        var numbers = NonEmpty.Create(3, 1, 4);

        Assert.Same(numbers, Assert.Some(numbers.ToNonEmptyOrNone()));
    }

    [FunckyProperty]
    public Property AssociativityHolds(NonEmpty<int> input, Func<int, NonEmpty<int>> selectorOne, Func<int, NonEmpty<int>> selectorTwo)
        => CheckAssert.Equal(input.SelectMany(selectorOne).SelectMany(selectorTwo), input.SelectMany(item => selectorOne(item).SelectMany(selectorTwo)));

    [FunckyProperty]
    public Property RightIdentityHolds(NonEmpty<int> input)
        => CheckAssert.Equal(input.SelectMany(item => NonEmpty.Create(item)), input);

    [FunckyProperty]
    public Property LeftIdentityHolds(int input, Func<int, NonEmpty<int>> function)
        => CheckAssert.Equal(NonEmpty.Create(input).SelectMany(function), function(input));

    [FunckyProperty]
    public Property TheTotalOperationsAgreeWithLinq(NonEmpty<int> input, Func<int, int, int> func)
        => (input.First() == Enumerable.First(input)
            && input.Last() == Enumerable.Last(input)
            && input.Min() == Enumerable.Min(input)
            && input.Max() == Enumerable.Max(input)
            && input.Aggregate(func) == Enumerable.Aggregate(input, func)).ToProperty();

    [FunckyProperty]
    public Property ToNonEmptyOrNoneRoundTrips(NonEmpty<int> input)
        => CheckAssert.Equal(Option.Some(input), input.ToList().ToNonEmptyOrNone());
}
