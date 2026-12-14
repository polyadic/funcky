# Semigroups and Monoids

*Since Funcky 4.1.0, on .NET 8 and newer.*

Many types have a natural way to combine two values into one: two amounts of money add up, two lists of errors
concatenate, two configurations merge. Funcky gives that a name, so that generic code can combine values of any such
type, and so that a whole sequence can be combined without passing a seed and an accumulator every time.

```cs
public sealed record Money(decimal Amount) : IMonoid<Money>
{
    public static Money Empty => new(0);

    public static Money Combine(Money left, Money right) => new(left.Amount + right.Amount);
}

Money total = invoices.Select(invoice => invoice.Amount).Fold();   // Money.Empty for no invoices
Money sum = shipping.Combine(handling);
```

## The two interfaces

```cs
public interface ISemigroup<TSelf> where TSelf : ISemigroup<TSelf>
{
    static abstract TSelf Combine(TSelf left, TSelf right);
}

public interface IMonoid<TSelf> : ISemigroup<TSelf> where TSelf : IMonoid<TSelf>
{
    static abstract TSelf Empty { get; }
}
```

A **semigroup** can combine. A **monoid** is a semigroup that also has an empty value. An implementation has to follow
two rules, which the names promise to the code that uses them:

* `Combine` is associative: `a.Combine(b).Combine(c)` equals `a.Combine(b.Combine(c))`. Grouping does not matter, so a
  sequence can be combined in any grouping, also in parallel. The order does matter: `Combine` does not have to be
  commutative, and concatenating lists is not.
* `Empty` changes nothing: `Empty.Combine(a)` and `a.Combine(Empty)` both equal `a`.

The members are static, so `left.Combine(right)` is an extension method that calls `TSelf.Combine(left, right)`.

## Combining

| Call                                     | Requires          | Result                                                         |
|------------------------------------------|-------------------|----------------------------------------------------------------|
| `left.Combine(right)`                    | `ISemigroup<T>`   | the combined value                                             |
| `IEnumerable<T>.Fold()`                  | `IMonoid<T>`      | all values combined from left to right; `Empty` if there are none |
| `NonEmpty<T>.Fold()`                     | `ISemigroup<T>`   | all values combined; no empty value needed, there is always one |
| `Option<T>.Combine(other)`               | `ISemigroup<T>`   | both values combined, a single value kept, or `None`           |
| `IEnumerable<Option<T>>.Fold()`          | `ISemigroup<T>`   | the present values combined, or `None` if there are none       |

`Option` turns every semigroup into a monoid, with `None` as the empty value: a missing value changes nothing.

```cs
Option<Money> discount = customerDiscount.Combine(campaignDiscount);  // whichever exist, added
```

## Built-in instances

| Type          | Kind      | Combine                                                             |
|---------------|-----------|---------------------------------------------------------------------|
| `NonEmpty<T>` | semigroup | concatenates; it has no empty value, so it cannot be a monoid       |
| `Unit`        | monoid    | there is only one `Unit`                                            |

`int`, `string` and the collections of the base class library are not semigroups. An interface cannot be added to a
type you do not own, and for most of them the choice would be arbitrary anyway: is combining two numbers adding,
multiplying or taking the larger one? Use what the base class library offers (`Sum`, `Max`, `string.Concat`), or wrap
the value in a type of your own that says which combination it means, like `Money` above.

## Why not generic math?

.NET has `IAdditionOperators` and `IAdditiveIdentity`, which all numbers implement. Combining is not always adding,
though: errors concatenate, configurations merge, and an `operator +` on them would be a surprise. For numbers LINQ
already has `Sum`.

## Availability

Static abstract interface members need .NET 7 or newer, so the interfaces, `Fold` and `Combine` exist in the `net8.0`
and newer assets of Funcky, and not in the `netstandard` ones.
