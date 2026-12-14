# NonEmpty Sequences

*Since Funcky 4.1.0.*

`NonEmpty<T>` is an immutable sequence with at least one element: a `Head` followed by a possibly empty `Tail`.
The type carries the guarantee, so the code that receives one does not have to check it again.

```cs
NonEmpty<int> numbers = NonEmpty.Create(3, 1, 4);   // head, then the tail

int smallest = numbers.Min();                        // 1: no exception, no Option
int first = numbers.First();                         // 3
```

## Why

[Finding one element](./enumerable-extensions/finding-one-element.md) explains why `First`, `Min` or the seedless
`Aggregate` either throw or need an `…OrNone` variant on an ordinary sequence: there may be nothing to return. Often
there always is something, because the code checked it before: an order has at least one line, a failed validation
has at least one error. `IEnumerable<T>` cannot say so, and every function that receives it has to handle the empty
case again, or trust that it cannot happen.

`NonEmpty<T>` checks once, where the sequence is created, and from then on those operations are total.

## Creating one

There are two ways, and both of them cannot produce an empty sequence:

```cs
// From a first element and any number of further ones.
var numbers = NonEmpty.Create(3, 1, 4);
var lines = NonEmpty.Create(firstLine, otherLines);   // otherLines: IEnumerable<OrderLine>, copied

// From any sequence, which may be empty.
Option<NonEmpty<Order>> orders = queryResult.ToNonEmptyOrNone();
```

`ToNonEmptyOrNone` is where the check happens: it returns `None` for an empty sequence, and you say what to do in
that case once, at the boundary. On `IAsyncEnumerable<T>` it is `ToNonEmptyOrNoneAsync`.

There is no collection expression `NonEmpty<int> numbers = [3, 1, 4];`. `[]` is a valid collection expression too,
and a collection builder could only reject it at runtime, so the compiler would no longer prove anything. For the
same reason `NonEmpty<T>` is a class and not a struct: `default` of a struct would be an empty sequence.

## What stays non-empty

These members are defined on `NonEmpty<T>` itself, so they take precedence over the LINQ operators of the same name:

| Member                                 | Result                                                                   |
|----------------------------------------|--------------------------------------------------------------------------|
| `Head`, `Tail`, `Count`, `this[index]` | the first element, all others, and the usual `IReadOnlyList<T>` members  |
| `First()`, `Last()`                    | the first or last element                                                |
| `Min()`, `Max()`                       | the smallest or largest element, compared by `Comparer<T>.Default`       |
| `MinBy(key)`, `MaxBy(key)`             | the element with the smallest or largest key; the first one on a tie     |
| `Aggregate(func)`                      | the accumulated value, with the first element as the seed                |
| `Select(selector)`                     | a `NonEmpty<TResult>` with as many elements                              |
| `SelectMany(selector)`                 | a `NonEmpty<TResult>`, for a selector that returns a `NonEmpty`          |
| `Append`, `Prepend`, `Concat`          | a new `NonEmpty<T>`; `Concat` accepts any sequence, also an empty one    |

`Select` and `SelectMany` also work in query syntax:

```cs
NonEmpty<string> labels =
    from size in NonEmpty.Create("S", "M", "L")
    from colour in NonEmpty.Create("red", "blue")
    select $"{size} {colour}";
```

Everything else is the LINQ operator on `IEnumerable<T>`, because the result may be empty: `Where`, `Skip`,
`Distinct` and so on return an `IEnumerable<T>`. Call `ToNonEmptyOrNone()` on the result if you need the guarantee
back.

Note that the total members only apply while the compiler knows the type is `NonEmpty<T>`. After a LINQ operator, or
once the value is passed as an `IEnumerable<T>`, `First()` is the LINQ method again and may throw.

## Equality

Two `NonEmpty<T>` are equal when they contain equal elements in the same order. That makes them usable in records and
as dictionary keys, and lets tests compare them with `Assert.Equal`.

## Combining

On .NET 8 and newer, `NonEmpty<T>` is a [semigroup](./semigroups-and-monoids.md): `first.Combine(second)`
concatenates two sequences, and `Fold()` combines a `NonEmpty` of semigroup values without needing an empty value.

## Serializing to JSON

A non-empty sequence is a JSON array. System.Text.Json already writes it as one, because it is an `IReadOnlyList<T>`;
reading it back needs the converter, which rejects an empty array with a `JsonException`. On .NET 11 nothing has to be
registered; on older frameworks register `NonEmptyJsonConverter` (or `NonEmptyJsonConverter<T>` in a source generated
context), as described for [Option](./option.md#serializing-to-json).

```cs
JsonSerializer.Serialize(NonEmpty.Create(1, 2, 3));            // [1,2,3]
JsonSerializer.Deserialize<NonEmpty<int>>("[]");               // throws JsonException
```

Like any other reference type, a JSON `null` reads as a `null` reference, so a `NonEmpty<T>?` property can be absent;
`JsonSerializerOptions.RespectNullableAnnotations` rejects it where the type says it cannot be.

Because a converter handles it, System.Text.Json treats a `NonEmpty<T>` property like any other converted value, not like a
collection, in two settings: `IgnoreReadOnlyProperties` skips a get-only `NonEmpty<T>` property (a get-only `List<T>` would be
written), and `[JsonNumberHandling]` on a `NonEmpty<int>` property is not supported. The options-level `NumberHandling` applies
to the elements. `ReferenceHandler.Preserve` is rejected with a `NotSupportedException`, because the elements are serialized in a
call of their own and the references could not be preserved across it; `ReferenceHandler.IgnoreCycles` works on .NET 8 and newer.
