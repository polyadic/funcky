# Either Monad

`Either<L, R>` holds a value of exactly one of two types. It is either `Left` with a value of type `L`,
or `Right` with a value of type `R`. Neither side is privileged by the type itself, but the API treats `Right`
as the success case and `Left` as the failure case, following the convention of other functional languages
(mnemonic: "right" is right).

That makes `Either<L, R>` the generalisation of [`Result<T>`](./result.md): a `Result<T>` is an
`Either<Exception, T>` with a few conveniences for exceptions. Reach for `Either<L, R>` when your failure case is
not an exception, for example a domain error type, a list of validation messages, or simply a second kind of
successful outcome.

```cs
public abstract record OrderError;
public sealed record CustomerNotFound(string CustomerId) : OrderError;
public sealed record OutOfStock(string ProductId, int Available) : OrderError;

Either<OrderError, Order> PlaceOrder(string customerId, string productId, int quantity);
```

The caller now sees from the signature not just that `PlaceOrder` can fail, but how, and the compiler can check
that every failure is handled.

## The same ladder, one more type parameter

Every operation from [`Option<T>`](./option.md) and `Result<T>` exists on `Either<L, R>`, operating on the
`Right` side. The `Left` value is passed through untouched, exactly like `None` or `Error`:

| `Result<T>`           | `Either<L, R>`         |
|-----------------------|------------------------|
| `Ok(value)`           | `Right(value)`         |
| `Error(exception)`    | `Left(value)`          |
| `Match(error, ok)`    | `Match(left, right)`   |
| `Switch(error, ok)`   | `Switch(left, right)`  |
| `InspectError`        | `InspectLeft`          |

`Select`, `SelectMany`, `OrElse`, `GetOrElse` and `Inspect` work the same way, and so does query syntax. As with
`Result<T>` there is no `Where`, because a filtered-out value would need a `Left` to replace it. The fallback overloads of `OrElse` and `GetOrElse` receive the `Left` value, so you can recover based on what went
wrong.

## Creating eithers

```cs
Either<OrderError, Order> right = Either<OrderError, Order>.Right(order);
Either<OrderError, Order> alsoRight = order;                    // implicit conversion from R
Either<OrderError, Order> viaReturn = Either<OrderError>.Return(order);

Either<OrderError, Order> left = Either<OrderError, Order>.Left(new OutOfStock(productId, available: 0));
Either<OrderError, Order> shorterLeft = Either.Left(error);   // error is an OrderError, Order comes from the target
```

Both type parameters are constrained to `notnull`. `Either.Left(value)` and `Either.Right(value)` only need the type of
the side they create: they return the case types `Left<L>` and `Right<R>`, which convert to an either with any type on
the other side. That makes them the short way to return either side, also from a conditional:

```cs
Either<OrderError, Order> Reserve(Product product, int quantity)
    => product.Stock >= quantity
        ? Either.Right(new Order(product, quantity))
        : Either.Left<OrderError>(new OutOfStock(product.Id, product.Stock));
```

The cases are generic structs, and those are invariant: a `Left<OutOfStock>` does not convert to an
`Either<OrderError, …>`, even though `OutOfStock` is an `OrderError`. Pass the base type as the type argument, as
above, when the value is of a derived type.

The implicit conversion from `R` is the one Funcky has always had. It also applies when both sides have the same
type: `Either<string, string> either = "value";` is a `Right`. Write `Either.Left(…)` or `Either.Right(…)` there to
make the side visible.

An either is a union of its two cases, so a `switch` expression can name the sides; the compiler checks that both
are handled:

```cs
string message = PlaceOrder(customerId, productId, quantity) switch
{
    Left<OrderError>(var error) => $"Failed: {error}",
    Right<Order>(var order) => $"Placed {order.Id}",
};
```

The cases are different types even when the sides are not, so the same works for an `Either<string, string>`. A type
pattern on the left value goes inside the case: `Left<OrderError>(OutOfStock outOfStock) => …`. As for
[options](./option.md#or-with-a-switch), C# 15 needs the type arguments of `Left<…>` and `Right<…>`; `Match` is the
shorter form while the language cannot infer them.

`Either<L, R>` has no valid `default`. The struct is marked `[NonDefaultable]`, [λ1009](./analyzer-rules/λ1009.md)
built into the `Funcky` package reports an error for `default(Either<…>)`, and any operation on such a value throws `NotSupportedException` at runtime.
Only `Equals`, `GetHashCode` and `ToString` stay total, so a defaulted value in a collection or a log message
does not throw.

`Either<L>.Return` looks odd at first. It is the monad's `Return` with the left type fixed and the right type
inferred, and it exists so that `Return` can be passed as a method group where the left type is already known:

```cs
Either<OrderError, Order> fallback = either.Match(left: Recover, right: Either<OrderError>.Return);
```

[λ1006](./analyzer-rules/λ1006.md) will point out that this particular example is `either.OrElse(Recover)`.

## Chaining

```cs
Either<OrderError, Order> PlaceOrder(string customerId, string productId, int quantity)
    => from customer in FindCustomer(customerId)
       from product in FindProduct(productId)
       from stock in ReserveStock(product, quantity)
       select new Order(customer, product, quantity);
```

All steps must share the same `Left` type. When they do not, `SelectLeft` maps the left side without touching the
right one, which is how you lift a step with a specific error type into a pipeline with a more general one:

```cs
Either<CustomerNotFound, Customer> LookupCustomer(string customerId);

Either<OrderError, Customer> FindCustomer(string customerId)
    => LookupCustomer(customerId).SelectLeft(notFound => (OrderError)notFound);
```

## Either as a result with a typed error

Funcky has no `Result<T, TError>`, because `Either<TError, T>` already is one: `Right` is the success, `Left` carries
the error, and every operator, query syntax included, works on the success and passes the error through. Use the
error type to say what can go wrong. Declare the `OrderError` hierarchy from the top of this chapter `closed` instead
of `abstract` (C# 15, .NET 11), and the compiler also knows every case:

```cs
public closed record OrderError;
public sealed record CustomerNotFound(string CustomerId) : OrderError;
public sealed record OutOfStock(string ProductId, int Available) : OrderError;

IActionResult response = PlaceOrder(customerId, productId, quantity).Match(
    left: error => error switch
    {
        CustomerNotFound notFound => NotFound($"no customer {notFound.CustomerId}"),
        OutOfStock outOfStock => Conflict($"only {outOfStock.Available} left"),
    },
    right: order => Created(order));
```

The `switch` needs no discard arm. When a new kind of error joins the hierarchy, every `switch` that does not handle
it gets a warning, so the new case cannot be forgotten.

### `Result`, `Either` or `Option`?

| Your failure is … | Use |
|---|---|
| a missing value, and the reason does not matter | [`Option<T>`](./option.md) |
| an exception: unexpected, from I/O or the base class library, possibly rethrown at the boundary | [`Result<T>`](./result.md) |
| an expected outcome that is part of your domain and that the caller handles | `Either<TError, T>` |
| several independent checks whose errors should all be reported, such as the fields of a form | [`Validation<TError, T>`](./validation.md) (since Funcky 4.1.0) |

An exception in a `Result<T>` keeps its stack trace and can be rethrown with `GetOrThrow`. An error in an
`Either<TError, T>` is a plain value: it has no stack trace, costs nothing to create, and the caller can handle every
case of it exhaustively.

The types meet at the boundaries between layers, for example when a repository returns a `Result<T>` and the domain
works with `Either<OrderError, T>`. Convert there instead of writing `Match` by hand: `ToEither()` turns a result
into an `Either<Exception, T>`, `SelectLeft` maps the exception to your error type, and `ToResult()` goes the other
way once the left side is an exception (all since Funcky 4.1.0, see the
[table of conversions](./result.md#converting-between-option-result-and-either)).

Like every monad, `Either` stops at the first error: in a chain of `SelectMany` or `from` clauses, the first `Left`
skips the rest. To report the errors of independent checks, combine them as a [`Validation`](./validation.md) with
`Zip`, which collects every error; `either.ToValidation()` and `validation.ToEither()` convert at the boundary. For a
sequence of eithers whose left and right values you both need, split it with [`Partition`](#partition).

## Operations specific to `Either<L, R>`

### `SelectLeft`

`Select` transforms the right value; `SelectLeft` transforms the left value. Together they let you map both
sides, and `Select` followed by `SelectLeft` is the bifunctor map you may know from other libraries.

### `Flip`

`Flip` swaps the sides, turning an `Either<L, R>` into an `Either<R, L>`. It is occasionally useful when a
method treats the "wrong" side as the success case, and you want to continue with the LINQ operators on the
other one.

### `LeftOrNone` and `RightOrNone`

Both project an `Either<L, R>` to an `Option<T>` for one side, discarding the other:

```cs
Option<OrderError> error = PlaceOrder(customerId, productId, quantity).LeftOrNone();
Option<Order> order = PlaceOrder(customerId, productId, quantity).RightOrNone();
```

The opposite direction is `Option<R>.ToEither(left)`, which turns a `None` into a `Left` with the given value:

```cs
Either<CustomerNotFound, Customer> LookupCustomer(string customerId)
    => customers.GetValueOrNone(customerId).ToEither(new CustomerNotFound(customerId));
```

This is the usual way to attach a reason to an option coming out of an `…OrNone` method, and it has a lazy
overload for a left value that is expensive to construct. Note that the left type is inferred from the argument,
so passing a `CustomerNotFound` yields an `Either<CustomerNotFound, …>`; specify the type arguments explicitly or
use `SelectLeft` when you need the base type.

### `ToResult`

*Since Funcky 4.1.0.*

An either whose left side is an exception converts to a [`Result`](./result.md) with `ToResult`, and
`Result<T>.ToEither()` goes back to an `Either<Exception, T>`. For another left type, turn it into an exception with
`SelectLeft` first:

```cs
Result<Order> order = PlaceOrder(customerId, productId, quantity)
    .SelectLeft(error => new OrderException(error))
    .ToResult();
```

The [table in the result chapter](./result.md#converting-between-option-result-and-either) lists every conversion
between `Option`, `Result` and `Either`.

### `DownCast`

`DownCast` keeps the right value if it has the requested type. Otherwise there is no reason to report, so you
supply the left value; `failedCast` is only called when the cast fails, and an existing left value passes through
unchanged:

```cs
Either<OrderError, Invoice> invoice = LoadDocument(path)
    .DownCast<Invoice>(failedCast: () => new OrderError.NotAnInvoice(path));
```

The test is the one of the `is` operator. To downcast the left value, `Flip` first and back afterwards. An upcast
of either side is a `Select` or `SelectLeft` with an explicit lambda return type:
`either.Select(object (right) => right)`. The static `DownCast<T>.From(either, failedCast)` and
`UpCast<T>.From(either)` remain.

## Working with many eithers

### `Sequence` and `Traverse`

`Traverse` runs a function returning `Either<L, R>` over a sequence and stops at the first `Left`:

```cs
Either<OrderError, IReadOnlyList<Order>> orders = orderRequests
    .Traverse(request => PlaceOrder(request.CustomerId, request.ProductId, request.Quantity));
```

`Sequence` is the same for a sequence that already holds eithers. Both also exist for swapping an
`Either<L, R>` with a monad inside its right side, such as `Either<L, Option<R>>` to `Option<Either<L, R>>`.

### `Partition`

`Partition` splits a sequence of eithers into all the left and all the right values, materializing the sequence:

```cs
var (errors, orders) = orderRequests
    .Select(request => PlaceOrder(request.CustomerId, request.ProductId, request.Quantity))
    .Partition();
```

There is also an overload that takes the selector directly, so the `Select` above can be folded into the
`Partition` call, and overloads that take a result selector receiving both lists.

## Serializing to JSON

System.Text.Json writes an either as an object with one property named after the side. On .NET 11 nothing has to be
registered; on older frameworks register the converter as described for [Option](./option.md#serializing-to-json).

```cs
JsonSerializer.Serialize(Either<string, int>.Left("not found")); // {"Left":"not found"}
JsonSerializer.Serialize(Either<string, int>.Right(42));         // {"Right":42}
```

The side is always explicit, so `Either<int, int>` reads back correctly too. The property names follow the options'
`PropertyNamingPolicy` (`JsonSerializerDefaults.Web` writes `left` and `right`) and honour
`PropertyNameCaseInsensitive` when reading. Anything other than an object with exactly one of the two properties
throws a `JsonException`. With a source generated context, list both payload types in it, as described for
[Option](./option.md#serializing-to-json).

## Where to go next

* [Option Monad](./option.md) explains the common API in more depth.
* [Result Monad](./result.md) is the specialisation for `Exception` as the left type.
