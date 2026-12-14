# Result Monad

`Result<T>` represents the outcome of a computation that may fail. It is either `Ok` with a value of type `T`,
or `Error` with an `Exception`. Where [`Option<T>`](./option.md) only tells you *that* something is missing,
`Result<T>` also tells you *why*.

The type is deliberately tied to `Exception`. Funcky does not introduce its own error hierarchy; the error case
carries whatever your code or the BCL already throws. This makes `Result<T>` the natural return type for a
function that would otherwise throw, and it means an error can be turned back into a thrown exception at the
boundary without losing information. When the error type should be something else, for example an expected
domain error that the caller handles case by case, use [`Either<TError, T>`](./either.md#either-as-a-result-with-a-typed-error):
it is Funcky's result with a typed error, and the Either chapter explains when to pick which.

## Think of it as `Option<T>` with a reason

Every method you know from `Option<T>` exists on `Result<T>` with the same name and the same meaning. The only
difference is that the empty case is called `error` instead of `none`, and that it carries a value:

| `Option<T>`        | `Result<T>`              |
|--------------------|--------------------------|
| `Some(value)`      | `Ok(value)`              |
| `None`             | `Error(exception)`       |
| `Match(none, some)`| `Match(error, ok)`       |
| `Switch(none, some)`| `Switch(error, ok)`     |
| `InspectNone`      | `InspectError`           |
| `ToNullable`       | `GetOrThrow`             |

`Select`, `SelectMany`, `OrElse`, `GetOrElse` and `Inspect` are identical, and query syntax works the same way.
The one operation missing is `Where`: filtering out a value would need an exception to put in the `Error` case,
and there is no sensible default for it. Apart from that, the ladder in the Option chapter, from "stay inside with
`Select`" to "handle both cases with `Match`", applies without change.

## Creating results

```cs
// Ok
Result<int> ok = Result.Ok(42);
Result<int> alsoOk = 42;                    // implicit conversion from T
Result<int> viaReturn = Result.Return(42);  // same as Ok, the name monads use

// Error
Result<int> error = Result<int>.Error(new InvalidOperationException("boom"));
Result<int> shorterError = Result.Error(new InvalidOperationException("boom")); // the value type comes from the target
```

The type parameter is constrained to `notnull`, and `Ok(null)` throws. Unlike `Option<T>`, a `Result<T>` has
no meaningful `default`: the struct is marked `[NonDefaultable]`, [λ1009](./analyzer-rules/λ1009.md) from
the `Funcky` package reports an error if you try to construct one with `default`, and `Match`, `Switch` and
everything built on them throw `NotSupportedException` at runtime for such a value, the same as for `Either`.
Only `Equals`, `GetHashCode` and `ToString` stay total, so a defaulted value in a collection does not throw.

`Result<T>.Error` has one side effect worth knowing about. If the exception has not been thrown yet, it has no
stack trace, and the error would be useless once it surfaces somewhere else. `Error` therefore captures the
current stack trace on the exception when none is set. The `Error(…)` call site is where the stack trace points,
which is almost always what you want.

### From a function that may throw

`Result.Try` runs a function and captures its outcome, so an exception-based API becomes a `Result` at the boundary:

```cs
Result<int> parsed = Result.Try(() => int.Parse(text));                  // Ok(42) or Error(FormatException)
Result<string> body = await Result.TryAsync(() => client.GetStringAsync(uri));
```

`TryAsync` awaits the task, so it captures an exception thrown while producing the task as well as one the task
faults with. Two kinds of exceptions are never captured by either form: those that signal a corrupted process
(`OutOfMemoryException`, `StackOverflowException`, `AccessViolationException`, `ThreadAbortException`) and
`OperationCanceledException`, because a cancelled operation has no result rather than an error result.

## Chaining operations that may fail

The typical use of `Result<T>` is a pipeline of steps where each step can go wrong and the first failure
should stop the rest:

```cs
Result<Order> PlaceOrder(string customerId, string productId, int quantity)
    => from customer in FindCustomer(customerId)
       from product in FindProduct(productId)
       from stock in ReserveStock(product, quantity)
       select new Order(customer, product, quantity);
```

If `FindCustomer` returns an `Error`, neither `FindProduct` nor `ReserveStock` run, and the `Error` is passed
through unchanged with its exception intact. There is no `try` and no `catch`, and the signature of `PlaceOrder`
tells the caller that it can fail. Compare that with the exception-based version, where the only way to know
which exceptions a method throws is to read its body.

### Casting the value with `DownCast`

`DownCast` is a step of that kind: it keeps the value if it has the requested type and turns the result into an
`Error` otherwise. The error holds an `InvalidCastException` that names both types, with a stack trace that starts
where `DownCast` was called. An existing error passes through unchanged:

```cs
Result<Invoice> invoice = LoadDocument(path).DownCast<Invoice>();
```

As with options, the test is the one of the `is` operator, and an upcast is a `Select` with an explicit lambda
return type: `result.Select(object (value) => value)`. The static `DownCast<T>.From(result)` and
`UpCast<T>.From(result)` remain.

## Recovering from an error

`OrElse` and `GetOrElse` have two overloads each. The one that takes a plain fallback discards the exception,
the one that takes a function receives it, so you can decide based on what went wrong:

```cs
// Discards the exception: every failure is treated the same.
Result<Config> config = ReadConfig(path).OrElse(Result.Ok(Config.Default));

// Receives the exception: recover from some failures, keep the rest.
Result<Config> config = ReadConfig(path).OrElse(exception => exception switch
{
    FileNotFoundException => Result.Ok(Config.Default),
    _ => Result<Config>.Error(exception),
});
```

The same applies to `GetOrElse`, which leaves the result and gives you a `T`:

```cs
int retries = ReadSetting("retries").GetOrElse(3);
int retries = ReadSetting("retries").GetOrElse(exception => LogAndDefault(exception, 3));
```

## Leaving the result at the boundary

### `Match` and `Switch`

As with options, `Match` is the general tool and should be the last one you reach for:

```cs
IActionResult response = PlaceOrder(customerId, productId, quantity).Match(
    error: exception => BadRequest(exception.Message),
    ok: order => Created(order));
```

`Switch` is the same for actions. Always name the arguments; [λ1003](./analyzer-rules/λ1003.md) enforces it, and
[λ1005](./analyzer-rules/λ1005.md) to [λ1007](./analyzer-rules/λ1007.md) flag `Match` calls that should have been
`GetOrElse` or `OrElse`.

A result is also a union of two case types, `Ok<T>` and `Error`, so a `switch` expression works too, and the compiler
checks that both cases are handled. `Error` is not generic and deconstructs into its exception, so you can match on
the exception's type right away:

```cs
IActionResult response = PlaceOrder(customerId, productId, quantity) switch
{
    Ok<Order>(var order) => Created(order),
    Error(OutOfStockException outOfStock) => Conflict(outOfStock.Message),
    Error(var exception) => BadRequest(exception.Message),
};
```

The cases are distinct types, so this works for a `Result<Exception>` as well. As for
[options](./option.md#or-with-a-switch), C# 15 needs the type argument of `Ok<…>`.

Both cases convert to a result. `Result.Error(exception)` is the short way to return an error, because it does not
need the value type: `return Result.Error(new FileNotFoundException(path));` works in any method returning a
`Result<T>`. The conversion sets the exception's stack trace, as `Result<T>.Error` does.

### `GetOrThrow`

`Result<T>` is often the right type inside your code and the wrong type at the edge, for example in a
`Main` method, a test, or a framework callback that expects exceptions. `GetOrThrow` returns the value in the
`Ok` case and rethrows the exception in the `Error` case:

```cs
Order order = PlaceOrder(customerId, productId, quantity).GetOrThrow();
```

The exception is rethrown with its original stack trace preserved, not wrapped and not reset. Together with the
capture in `Error`, this means a failure deep in a pipeline reports the location where it was created, even
though the `throw` happens somewhere else entirely.

### `Inspect` and `InspectError`

Both run an action and return the result unchanged, which is convenient for logging in the middle of a chain:

```cs
Result<Order> order = PlaceOrder(customerId, productId, quantity)
    .Inspect(order => logger.LogInformation("placed order {Id}", order.Id))
    .InspectError(exception => logger.LogError(exception, "order failed"));
```

## Converting between `Option`, `Result` and `Either`

When code that returns an option, a result, an either or a [validation](./validation.md) meets code that expects one
of the others, convert instead of writing the `Match` by hand. The conversions marked 4.1.0 are new in Funcky 4.1.0:

| From | To | Conversion | Since |
|---|---|---|---|
| `Option<T>` | `Result<T>` | `option.ToResult(exception)` or `option.ToResult(() => exception)` | 4.1.0 |
| `Option<R>` | `Either<L, R>` | `option.ToEither(left)` or `option.ToEither(() => left)` | |
| `Result<T>` | `Option<T>` | `result.OkOrNone()`, which discards the exception | 4.1.0 |
| `Result<T>` | `Option<Exception>` | `result.ErrorOrNone()` | 4.1.0 |
| `Result<T>` | `Either<Exception, T>` | `result.ToEither()` | 4.1.0 |
| `Either<L, R>` | `Option<L>` / `Option<R>` | `either.LeftOrNone()` / `either.RightOrNone()` | |
| `Either<TException, R>` | `Result<R>` | `either.ToResult()`, for a left side that is an exception | 4.1.0 |
| `Option<T>` | `Validation<TError, T>` | `option.ToValidation(error)` or `option.ToValidation(() => error)` | 4.1.0 |
| `Either<L, R>` | `Validation<L, R>` | `either.ToValidation()`, the left value becomes the only error | 4.1.0 |
| `Validation<TError, T>` | `Either<NonEmpty<TError>, T>` | `validation.ToEither()` | 4.1.0 |
| `Validation<TError, T>` | `Option<T>` / `Option<NonEmpty<TError>>` | `validation.ValidOrNone()` / `validation.ErrorsOrNone()` | 4.1.0 |

```cs
Result<Customer> customer = customers.GetValueOrNone(customerId)
    .ToResult(() => new CustomerNotFoundException(customerId));

Option<Config> config = ReadConfig(path)
    .InspectError(exception => logger.LogWarning(exception, "using the default config"))
    .OkOrNone();
```

Like `Result<T>.Error`, `ToResult` sets the stack trace of an exception that was never thrown, so it points at
the conversion. The factory overload only creates the exception when the option is empty.

An either with another left type converts to a result after `SelectLeft` turned the left side into an exception:
`either.SelectLeft(error => new OrderException(error)).ToResult()`.

## Working with many results

### `Sequence` and `Traverse`

A sequence of results is rarely what you want to hand on; usually you want one result that is `Ok` with all the
values, or the first `Error`. `Sequence` does exactly that for an `IEnumerable<Result<T>>`, and `Traverse` combines
it with a `Select`:

```cs
Result<IReadOnlyList<Order>> orders = orderRequests
    .Traverse(request => PlaceOrder(request.CustomerId, request.ProductId, request.Quantity));
```

If every call succeeds, the result is `Ok` with a list of orders. If any call fails, the result is that `Error`,
and the remaining requests are not processed.

### `Partition`

When you want to process everything and collect both the failures and the successes, `Partition` splits an
`IEnumerable<Result<T>>` into two lists:

```cs
var (errors, orders) = orderRequests
    .Select(request => PlaceOrder(request.CustomerId, request.ProductId, request.Quantity))
    .Partition();

logger.LogWarning("{Count} orders failed", errors.Count);
```

`Partition` materializes the whole sequence. It is also available with a result selector that receives both
lists as separate parameters.

### Combining with other monads

`Traverse` and `Sequence` also exist for swapping a `Result<T>` with another monad that sits inside it:
`Result<Option<T>>` becomes `Option<Result<T>>`, `Result<Either<L, R>>` becomes `Either<L, Result<R>>`, and so on
for `Lazy<T>`, `Reader<E, T>` and `IEnumerable<T>`. The same operations exist in the other direction on
`Option<T>`, so `Option<Result<T>>.Sequence()` gives you a `Result<Option<T>>`.

## Serializing to JSON

System.Text.Json writes a result as an object with an `Ok` or an `Error` property. On .NET 11 nothing has to be
registered; on older frameworks register the converter as described for [Option](./option.md#serializing-to-json). The
error is written as the exception's type name and message:

```cs
JsonSerializer.Serialize(Result.Ok(42));
// {"Ok":42}

JsonSerializer.Serialize(Result<int>.Error(new InvalidOperationException("boom")));
// {"Error":{"Type":"System.InvalidOperationException","Message":"boom"}}
```

Reading an error back gives a result holding a `DeserializedException` with the original `TypeName` and `Message`.
The original exception type is never created from JSON: letting the input pick a type to instantiate would let it pick
which code runs. Writing a `DeserializedException` writes its `TypeName` again, so the JSON stays the same across any
number of round trips. Unknown properties of the error object are ignored, so other services may add their own.

```cs
switch (JsonSerializer.Deserialize<Result<int>>(json))
{
    case Ok<int>(var value):
        Use(value);
        break;
    case Error(DeserializedException error):
        logger.LogWarning("{Type}: {Message}", error.TypeName, error.Message);
        break;
}
```

The type pattern inside the error case does the cast that `Switch` would leave to you.

The property names follow `PropertyNamingPolicy`, and a source generated context needs the payload type as well, as
described for [Option](./option.md#serializing-to-json).

## Where to go next

* [Option Monad](./option.md) explains the common API in more depth; everything there applies here too.
* [Either Monad](./either.md) is the choice when the error should be something other than an `Exception`.
