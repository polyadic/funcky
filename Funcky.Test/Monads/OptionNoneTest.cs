namespace Funcky.Test.Monads;

/// <summary><see cref="Option.None"/> is the empty case without a type argument; it converts to an empty option of any item type.</summary>
public sealed class OptionNoneTest
{
    [Fact]
    public void ConvertsToAnEmptyOptionOfAnyItemType()
    {
        Option<int> number = Option.None;
        Option<string> text = Option.None;

        Assert.None(number);
        Assert.None(text);
    }

    [Fact]
    public void WorksAsReturnValueAndInAConditional()
    {
        Assert.None(Find(1));
        Assert.Some(3, Find(3));
        Assert.None(Pick(false));

        static Option<int> Find(int candidate)
        {
            if (candidate < 2)
            {
                return Option.None;
            }

            return candidate;
        }

        static Option<int> Pick(bool condition)
            => condition ? 42 : Option.None;
    }

    [Fact]
    public void ADefaultNextToItIsNone()
    {
        // Both branches are None: the default literal is default(None), not a wrapped default(int), so λ0004 stays silent.
        Assert.None(Pick(true));
        Assert.None(Pick(false));

        static Option<int> Pick(bool condition)
            => condition ? Option.None : default;
    }

    [Fact]
    public void WorksAsAnArgument()
    {
        Assert.Equal(7, GetOrElse(Option.None, 7));

        static int GetOrElse(Option<int> option, int fallback)
            => option.GetOrElse(fallback);
    }

    [Fact]
    public void EqualsTheTypedNone()
    {
        Assert.Equal(Option<int>.None, (Option<int>)Option.None);
        Assert.True(Option<int>.None == Option.None);
        Assert.False(Option.Some(1) == Option.None);
    }

    [Fact]
    public void IsTheValueOfTheNoneCase()
    {
        Option<int> option = Option.None;

        Assert.True(option is None);
        Assert.Equal(default, Option.None);
    }
}
