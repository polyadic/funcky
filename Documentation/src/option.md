# Option Monad

`Option<T>` represents a value that may be absent. It is either `Some` with a value of type `T`, or `None`.
That is the whole type. Everything else in this chapter is about what you can do with it.

If you have used `Nullable<T>` or nullable reference types, the idea is familiar. The difference is in the API.
`Nullable<T>` lets you check `HasValue` and then read `Value`. `Option<T>` does not. Instead, you pass the option
a function describing what should happen with the value, and the option applies it only if a value exists.

## Think of it as a list with at most one element

The mental model that makes `Option<T>` click for LINQ users: **an `Option<T>` is a sequence with zero or one elements.**

You never write this with a list:

```cs
IEnumerable<int> numbers = GetNumbers();
var doubled = new List<int>();
if (numbers.Any())
{
    foreach (var n in numbers)
    {
        doubled.Add(n * 2);
    }
}
```

You write `numbers.Select(n => n * 2)`, and an empty input simply produces an empty output. `Option<T>` gives you the
same operations with the same names and the same semantics. `Select` on a `None` is a `None`. `Where` can turn a
`Some` into a `None`. `SelectMany` chains operations that each might produce nothing. Query syntax works.

Funcky even lets you take the model literally: `option.ToEnumerable()` gives you the zero-or-one-element sequence,
and list patterns match on it directly:

```cs
string Describe(Option<int> option)
    => option switch
    {
        [var value] => $"Some({value})",
        [] => "None",
    };
```

## Creating options

```cs
// Some
Option<int> some = Option.Some(42);
Option<int> alsoSome = 42;                  // implicit conversion from T
Option<int> viaReturn = Option.Return(42);  // same as Some, the name monads use

// None
Option<int> none = Option<int>.None;
Option<int> shorterNone = Option.None;      // converts to an option of any item type
Option<int> alsoNone = default;             // default is a valid None

Option<int> Find(int id) => id > 0 ? Lookup(id) : Option.None;

// From a nullable
Option<string> fromNullable = Option.FromNullable(Environment.GetEnvironmentVariable("HOME"));

// From a condition
Option<int> even = (number % 2 == 0).Then(number);                // Some(number) when true, None otherwise
Option<string> name = user.HasName.Then(() => user.Name);          // the selector only runs when true
Option<IFormFile> file = request.HasFormContentType.Then(() => request.Form.Files.FirstOrNone()); // flattening
```

In a conditional, `Option.None` takes its type from the other branch, so make that branch an option too:
`found ? Option.Some(item) : Option.None`. With a plain value in the other branch, the conditional gets the type of
that value if `None` converts to it. For an `item` of type `object` that is `object`: the `None` is boxed, and the
result converts to `Some(None)` instead of an empty option.

The type parameter is constrained to `notnull`. An `Option<string?>` does not exist, because "absent" is what `None`
is for. `Option.FromNullable` is the bridge: it maps `null` to `None` and anything else to `Some`.

Most options you will work with do not come from these constructors. They come from the many `…OrNone` methods Funcky
adds to the BCL, which replace `null` returns, `-1` sentinels, exceptions and `Try…` out-parameters with an `Option<T>`:

```cs
Option<int> parsed = "42".ParseInt32OrNone();
Option<string> first = names.FirstOrNone();
Option<int> index = text.IndexOfOrNone(':');
Option<User> user = usersById.GetValueOrNone(id);
```

See [The TryVerb-pattern](./try-pattern.md) and [String Extensions](./string-extensions.md) for the full lists.

## How do I get the value out?

This is the question every newcomer asks, and the rest of this chapter is the answer. There is no `Value`
property and no `GetOrThrow`. The methods below are ordered from the ones you should reach for first to the
ones that exist only for interop with imperative code. When you find yourself further down the ladder than
necessary, the built-in analyzers and the `Funcky.Analyzers` package will usually tell you.

### 1. Don't. Stay inside with `Select`

Most of the time you do not need the value out. You need to do something with it and are happy to get an option
back. That is `Select`, exactly as in LINQ:

```cs
Option<int> length = "42".ParseInt32OrNone().Select(n => n * 2);

// or in query syntax
Option<int> length =
    from n in "42".ParseInt32OrNone()
    select n * 2;
```

If the input is `None`, the lambda never runs and the result is `None`. No check, no branch, no way to forget the
empty case.

The selector has to return a value, not `null`: `TResult` is constrained to `notnull`. If it can return `null`, for
example `user => user.MiddleName` with a `string?` property, the compiler reports CS8714 ("Nullability of type argument
'string?' doesn't match 'notnull' constraint") at the call. The repair is `SelectMany` with `Option.FromNullable`, which
turns the `null` into `None`; the `Funcky.Analyzers` package offers this rewrite as a code fix for CS8714:

```cs
Option<string> middleName = user.SelectMany(u => Option.FromNullable(u.MiddleName));
```

### 2. Chain operations that might each fail with `SelectMany`

When the function you want to apply itself returns an option, `Select` would give you an `Option<Option<T>>`.
`SelectMany` flattens that, again exactly as in LINQ:

```cs
Option<User> FindRequestingUser(IReadOnlyDictionary<string, string> headers)
    => from header in headers.GetValueOrNone("X-User-Id")
       from id in header.ParseInt32OrNone()
       from user in userRepository.FindOrNone(id)
       select user;
```

Three lookups, each of which can fail, and no `if` in sight. If any step yields `None`, the whole expression is `None`.
This is the operation that makes `Option<T>` a monad, and it is the reason the type exists.

### 3. Filter with `Where`

`Where` turns a `Some` into a `None` when the predicate is false:

```cs
Option<int> positive = "42".ParseInt32OrNone().Where(n => n > 0);
```

Again this composes with query syntax, so `from n in ... where n > 0 select n` reads exactly like it would over a list.

#### Filter by type with `DownCast`

When the item's static type is a base type or an interface and you only care about one derived type, `DownCast`
keeps the item if it is of that type and gives `None` otherwise. It is what `OfType` does on a sequence, for a
sequence of at most one element:

```cs
bool cannotReadRemoteService = section
    .LeftOrNone()
    .DownCast<ServerIniUpdateSection.Exists>()
    .Select(exists => exists.IsServiceOnOtherMachine)
    .GetOrElse(false);
```

The test is the one of the `is` operator, so derived classes, interfaces and unboxing all count (`Option<object>`
holding `42` downcasts to `Option<int>`), but user-defined conversions do not. `DownCast<T>.From(option)` does the
same thing as a static call, which is the older form and still works.

There is no fluent `UpCast`. Upcasting cannot fail, so it is a `Select` with an explicit lambda return type, and the
compiler still checks that the cast is valid:

```cs
Option<object> item = Option.Some("hello world").Select(object (text) => text);
```

The static `UpCast<T>.From(option)` remains, and it is the only form for `Lazy<T>`.

### 4. Provide a fallback with `GetOrElse` or `OrElse`

Eventually a value has to leave the option, usually at the boundary to code that does not use `Option<T>`.
The safe way to do that is to say what happens in the `None` case.

`GetOrElse` produces a plain `T` by supplying a fallback value:

```cs
int port = configuration.GetValueOrNone("port")
    .SelectMany(ParseExtensions.ParseInt32OrNone)
    .GetOrElse(8080);

// Lazy variant if the fallback is expensive to compute
string name = user.Select(u => u.Name).GetOrElse(() => LookupDefaultName());
```

`OrElse` stays inside the option and supplies an alternative option instead, which is what you want when you have
several places to look:

```cs
Option<string> setting = environmentVariable
    .OrElse(configurationFile)
    .OrElse(() => ReadFromRegistry());
```

### 5. Handle both cases with `Match`

`Match` is the most general way to leave an option. You provide a function for each case and get back whatever
those functions return:

```cs
string message = "42".ParseInt32OrNone().Match(
    none: "That was not a number",
    some: n => $"You entered {n}");
```

Every other method in this chapter could be written with `Match`, and that is exactly why you should treat it as
the last resort rather than the first. When one branch of a `Match` is the identity, you wanted `GetOrElse`.
When the `some` branch just wraps the value again, you wanted `OrElse` or `SelectMany`. The analyzers
[λ1005](./analyzer-rules/λ1005.md) to [λ1008](./analyzer-rules/λ1008.md) flag these cases and offer a code fix.

Always name the arguments (`none:`, `some:`). Both are functions of a similar shape and swapping them compiles.
[λ1003](./analyzer-rules/λ1003.md) enforces this.

#### Or with a `switch`

An option is also a union of two case types, `Some<T>` and `None`, so a `switch` expression can name both cases. The
compiler checks that it is exhaustive, so there is no discard arm, and a forgotten case is warning CS8509:

```cs
string message = "42".ParseInt32OrNone() switch
{
    Some<int>(var n) => $"You entered {n}",
    None => "That was not a number",
};
```

The same goes for `is`: `option is Some<int>(var n)` tests for a value and `option is None` for the empty case.
Matching does not allocate, not even in code that is generic over the item type (`Some<T>(var item)`). Prefer a
`switch` where its arms are as short as the `Match` lambdas would be, or where you want to combine the case with
other patterns (`Some<int>(> 0 and var n)`). The older list pattern `option is [var n]` keeps working.

C# 15 cannot infer the type argument of `Some<int>` from the option yet, so you have to write it. The C# team is
working on [inference for type patterns](https://github.com/dotnet/csharplang/blob/main/proposals/inference-for-type-patterns.md),
which would shorten the arm to `Some(var n)` without a change in Funcky. Until then, `Match` is the shorter form
when the item type is long.

A pattern that every case satisfies is true for an empty option too: `option is object`, `option is { }` and
`option is not null` only ask whether the option is in a case, and every option is. Test for a value with
`Some<T>`, the list pattern (`[var n]`) or `Match`.

A `Some<T>` converts to an option, and so does `None`. `Option.Some(42)` stays the way to create an option, because
it infers its type argument; create a `Some<T>` directly only where you need the case itself.

A union needs C# 15, but it works on every target framework:
on frameworks older than .NET 11, Funcky ships the attribute the compiler looks for.

### 6. Perform side effects with `Switch`, `AndThen` and `Inspect`

Functional code tries to push side effects to the edges, but eventually something has to be printed or written.

`Switch` is `Match` for actions; it returns nothing:

```cs
"42".ParseInt32OrNone().Switch(
    none: () => Console.WriteLine("not a number"),
    some: n => Console.WriteLine($"got {n}"));
```

`AndThen` runs an action only in the `Some` case:

```cs
userRepository.FindOrNone(id).AndThen(user => SendWelcomeMail(user));
```

`Inspect` and `InspectNone` run an action and hand the option back unchanged, which is useful for logging in the
middle of a chain, in the same way `Inspect` works on `IEnumerable<T>`:

```cs
Option<User> user = FindUser(id)
    .Inspect(u => logger.LogDebug("found {User}", u.Name))
    .InspectNone(() => logger.LogWarning("user {Id} not found", id));
```

### 7. Leave the world of options at the boundary

Sometimes the code on the other side speaks `null` or `IEnumerable<T>`, and you have to translate:

```cs
string? nullable = option.ToNullable();        // Some(x) -> x, None -> null
IEnumerable<int> items = option.ToEnumerable(); // Some(x) -> [x], None -> []
```

`ToNullable` is the right tool at an API boundary. Inside your own code prefer to keep the option;
[λ1008](./analyzer-rules/λ1008.md) will flag a `Match` that re-implements it.

When the other side wants a reason for the missing value, convert to a [`Result`](./result.md) or an
[`Either`](./either.md) instead (`ToResult` since Funcky 4.1.0):

```cs
Result<Customer> customer = customers.GetValueOrNone(customerId)
    .ToResult(() => new CustomerNotFoundException(customerId));
Either<CustomerNotFound, Customer> customer = customers.GetValueOrNone(customerId)
    .ToEither(new CustomerNotFound(customerId));
```

The [table in the result chapter](./result.md#converting-between-option-result-and-either) lists every conversion
between the three types.

#### Serializing to JSON

JSON is a boundary too, and the option already speaks its language: System.Text.Json writes `Some(x)` as `x` and
`None` as `null`, and reads them back the same way. A missing property reads as `None`. On .NET 11 nothing has to be
registered.

```cs
record MedicalId(string BloodType, Option<Person> EmergencyContact);

JsonSerializer.Serialize(new MedicalId("B-", Option<Person>.None));
// {"BloodType":"B-","EmergencyContact":null}
```

The converter also works with a source generated `JsonSerializerContext`. List the payload type in the context as
well, because the generator does not look inside the option:

```cs
[JsonSerializable(typeof(MedicalId))]
[JsonSerializable(typeof(Person))]
partial class AppJsonContext : JsonSerializerContext;
```

Before .NET 11 the types carry no converter, because an attribute could only name a factory that creates generic
types at runtime, which native AOT cannot do. Register the converters yourself there. With reflection, add the
factories once; with a source generated context, name a closed converter per payload type, which also works with
native AOT:

```cs
var options = new JsonSerializerOptions
{
    Converters = { new OptionJsonConverter(), new EitherJsonConverter(), new ResultJsonConverter() },
};

[JsonSourceGenerationOptions(Converters = [typeof(OptionJsonConverter<Person>)])]
[JsonSerializable(typeof(MedicalId))]
[JsonSerializable(typeof(Person))]
partial class AppJsonContext : JsonSerializerContext;
```

Because `Some(None)` and `None` both write `null`, an `Option<Option<T>>` does not survive a round trip.
[`Either`](./either.md#serializing-to-json) and [`Result`](./result.md#serializing-to-json) use an object with one
property instead.

The payload is written by a converter call of its own, so `ReferenceHandler.Preserve` cannot keep track of references
across it. Since Funcky 4.1.0 the converters of `Option`, `Result` and `Either` throw a `NotSupportedException` for a
payload that would carry reference metadata (an object or a collection) instead of writing `$id` values that clash with
the enclosing document: an object, a collection, a struct with members, or an `object` payload. Payloads with a converter
of their own, such as numbers, strings and dates, and `ReferenceHandler.IgnoreCycles` (on .NET 8 and newer), keep working.

### 8. `TryGetValue`, only where the language forces you

There is one escape hatch, `TryGetValue(out var value)`, and the built-in analyzer [λ0001](./analyzer-rules/λ0001.md)
reports an error if you use it anywhere except the two places where nothing else works: a loop condition and a
`catch … when` filter.

```cs
// A loop condition: you cannot write this with Select or Match.
var current = first;
while (current.TryGetValue(out var value))
{
    yield return value;
    current = successor(value);
}
```

With C# 15 a pattern says the same without the `out` parameter: `while (current is Some<T>(var value))`.
Stay with `TryGetValue` in loops for now, though: the compiler of the .NET 11.0.100 SDK reports a bogus CS8655
("does not handle some null inputs") on every `switch` expression over a union in a method that also contains such
a `while` loop, local functions included.

A pattern is the same escape hatch, so the same discipline applies: λ0001 only sees `TryGetValue`, but
`option is Some<int>(var n) ? n : 0` is still `GetOrElse(0)` written the long way.

If you find yourself wanting `TryGetValue` in ordinary code, go back up the ladder. There is almost always a
`Select`, `SelectMany` or `GetOrElse` that says the same thing without the check.

## Putting it together

Here is the shape of a typical function that uses options throughout. Notice that the only place a value leaves an
option is the last line, and that place states what happens when there is none:

```cs
string Greeting(IReadOnlyDictionary<string, string> headers)
    => (from header in headers.GetValueOrNone("X-User-Id")
        from id in header.ParseInt32OrNone()
        from user in userRepository.FindOrNone(id)
        where user.IsActive
        select $"Welcome back, {user.Name}")
        .GetOrElse("Welcome, stranger");
```

Compare that with the imperative version and count the `if` statements it would need. Every one of them is a place
where a `null` could slip through. Here, the compiler does not let it.

## Where to go next

* [The TryVerb-pattern](./try-pattern.md) lists the `…OrNone` methods that produce options from BCL calls.
* [Finding one element](./enumerable-extensions/finding-one-element.md) covers `FirstOrNone` and friends on
  sequences, and [`WhereSelect`](./enumerable-extensions/filtering-and-partitioning.md#whereselect) is how
  options and sequences combine.
* The [`if null` case study](./case-studies/if-null-to-option.md) walks through migrating an existing method.
* [`Result<T>`](./result.md) and [`Either<L, R>`](./either.md) follow the same ladder, with an error value in place of `None`.
