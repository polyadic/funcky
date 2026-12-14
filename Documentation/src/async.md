# Funcky.Async and IAsyncEnumerable

Everything in this book so far was synchronous. This chapter covers the asynchronous side of Funcky: the
`IAsyncEnumerable<T>` counterparts of the [IEnumerable extensions](./enumerable-extensions/enumerable-extensions.md),
the `AsyncSequence` constructors, `RetryAsync`, and what it means to `await` an `Option<Task<T>>`.

## Where the APIs live

The asynchronous APIs have two homes, and which one you use depends only on your target framework.

* **.NET 10 and newer:** they are part of the `Funcky` package itself. `IAsyncEnumerable<T>` LINQ (`System.Linq.AsyncEnumerable`)
  is in the base class library since .NET 10, so Funcky can build on it without an extra dependency. You need no second
  package.
* **Older frameworks** (`netstandard2.0`, `netstandard2.1`, .NET 8 and .NET 9): they are in the `Funcky.Async` package,
  which compiles the same sources against
  [System.Linq.AsyncEnumerable](https://www.nuget.org/packages/System.Linq.AsyncEnumerable), the very library that is
  part of .NET 10, so the operators have the same shapes on both sides. A project that references
  [System.Linq.Async](https://www.nuget.org/packages/System.Linq.Async) needs version 7, which forwards to the same
  package; see the [upgrade guide](./upgrade-guide.md) for older references.

The `net10.0` and `net11.0` assets of `Funcky.Async` contain nothing but type forwards to `Funcky`. A project that referenced
`Funcky.Async` on .NET 8 and then retargets to .NET 10 therefore keeps the package reference working, and can drop
it whenever convenient. The two sides are also source compatible: `AdjacentGroupBy` returns
`IAsyncEnumerable<IGrouping<TKey, T>>` everywhere, and `Chunk(size)` without a result selector is the one of
`System.Linq.AsyncEnumerable` everywhere (it yields `T[]`; the overloads with a result selector are Funcky's and keep
`IReadOnlyList<T>`).

Namespaces and type names are otherwise the same on both sides: the extension
methods are in `Funcky.Extensions.AsyncEnumerableExtensions`, the constructors in `Funcky.AsyncSequence`, retrying in
`Funcky.AsyncFunctional`, and the `Option` awaiters in `Funcky.Monads.OptionAsyncExtensions`. With `FunckyImplicitUsings`
on, the first three namespaces are imported for you; `AsyncFunctional` is not imported statically, so `RetryAsync` is
called as `AsyncFunctional.RetryAsync` unless you add `using static Funcky.AsyncFunctional;`.

## The mental model: the .NET 10 vocabulary

`System.Linq.AsyncEnumerable` has one rule for operators that take a callback: **there is one name per operator**, and
the asynchronous form of the callback receives the cancellation token of the enumeration as its last parameter.
`Select` takes either a `Func<T, TResult>` or a `Func<T, CancellationToken, ValueTask<TResult>>`; there is no
`SelectAwait`. Funcky follows the same rule, on .NET 10 and in `Funcky.Async` alike:

```cs
IAsyncEnumerable<Order> orders = …;

// Synchronous delegate: same as on IEnumerable<T>.
var logged = orders.Inspect(order => logger.LogInformation("{Id}", order.Id));

// Asynchronous delegate: (item, cancellationToken) => ValueTask.
var audited = orders.Inspect(async (order, cancellationToken) => await audit.RecordAsync(order, cancellationToken));

// You do not need the token? Discard it.
var saved = orders.Inspect(async (order, _) => await repository.SaveAsync(order));
```

The token the delegate receives is the one passed to `GetAsyncEnumerator`, typically through
`await foreach (var x in xs.WithCancellation(token))`, or the `cancellationToken` argument of a terminal operator such
as `FirstOrNoneAsync(predicate, cancellationToken)`. Passing it on to the asynchronous call inside the delegate is what
makes cancelling the enumeration also cancel the work in progress.

Always write the two-parameter form for an asynchronous delegate, even when you discard the token. The one-parameter
`async order => …` has no asynchronous overload to bind to once the obsolete `…Await` methods are gone, and C# would
happily convert it to the `Action<T>` overload as an `async void` lambda. The enumeration then continues without
awaiting the callback, and an exception thrown by it does not fail the enumeration: it is posted to the captured
synchronization context or, without one, surfaces as an unhandled exception that can take the process down.

## The operator families

Most operators marked ⁂ in the [IEnumerable Extensions](./enumerable-extensions/enumerable-extensions.md) table exist
on `IAsyncEnumerable<T>` with the same name and the same behaviour. Operators that return a sequence keep their name
(`Pairwise`, `Merge`, `WithIndex`, …); operators that return a single value get the `Async` suffix and return a
`ValueTask` (`ElementAtOrNoneAsync`, `AggregateOrNoneAsync`, `MaterializeAsync`, …). The operators below are the ones that take
a delegate and therefore come in a synchronous and an asynchronous form.

### Lazy operators with an asynchronous delegate

These return an `IAsyncEnumerable<T>` and do nothing until enumerated. The asynchronous delegate is the
synchronous one plus a `CancellationToken` parameter, returning a `ValueTask`.

| Operator          | Synchronous delegate                     | Asynchronous delegate                                                |
|-------------------|------------------------------------------|----------------------------------------------------------------------|
| `AdjacentGroupBy` | `Func<T, TKey>` key selector (plus optional element and result selectors) | `Func<T, CancellationToken, ValueTask<TKey>>`, same for the element and result selectors |
| `Chunk`           | `Func<IReadOnlyList<T>, TResult>` result selector | `Func<IReadOnlyList<T>, CancellationToken, ValueTask<TResult>>`      |
| `ExclusiveScan`   | `Func<TAccumulate, T, TAccumulate>`      | `Func<TAccumulate, T, CancellationToken, ValueTask<TAccumulate>>`    |
| `InclusiveScan`   | `Func<TAccumulate, T, TAccumulate>`      | `Func<TAccumulate, T, CancellationToken, ValueTask<TAccumulate>>`    |
| `Inspect`         | `Action<T>`                              | `Func<T, CancellationToken, ValueTask>`                              |
| `WhereSelect`     | `Func<T, Option<TResult>>`, or with an index `Func<T, int, Option<TResult>>` | `Func<T, CancellationToken, ValueTask<Option<TResult>>>`, or `Func<T, int, CancellationToken, ValueTask<Option<TResult>>>` |

```cs
// Look up each id, skip the ones that are not found, with one name for the operator.
IAsyncEnumerable<Customer> customers = ids
    .WhereSelect(async (id, cancellationToken) => await customerStore.FindOrNoneAsync(id, cancellationToken));

// Running total with an asynchronous exchange rate lookup.
IAsyncEnumerable<decimal> runningTotal = payments
    .InclusiveScan(0m, async (total, payment, cancellationToken) => total + await ToChf(payment, cancellationToken));
```

For `AdjacentGroupBy` and `Chunk` note what the asynchronous delegate applies to: the key or result selector. The
grouping and chunking itself is the same as in the synchronous operator.

### Terminal aggregations with an asynchronous delegate

These enumerate the whole input (or as much as they need) and return a `ValueTask`. All of them take a trailing
`CancellationToken cancellationToken = default`, and the asynchronous delegate receives that same token.

| Operator            | Returns                                    | Asynchronous delegate                                                      |
|---------------------|--------------------------------------------|----------------------------------------------------------------------------|
| `AverageOrNoneAsync`| `ValueTask<Option<double>>` (or `float`/`decimal`) | selector `Func<T, CancellationToken, ValueTask<int>>` and the other numeric types, also returning `Option<…>` |
| `FirstOrNoneAsync`  | `ValueTask<Option<T>>`                     | predicate `Func<T, CancellationToken, ValueTask<bool>>`                    |
| `LastOrNoneAsync`   | `ValueTask<Option<T>>`                     | predicate `Func<T, CancellationToken, ValueTask<bool>>`                    |
| `SingleOrNoneAsync` | `ValueTask<Option<T>>`                     | predicate `Func<T, CancellationToken, ValueTask<bool>>`                    |
| `MaxOrNoneAsync`    | `ValueTask<Option<TResult>>`               | selector `Func<T, CancellationToken, ValueTask<TResult>>` or `…ValueTask<Option<TResult>>>` |
| `MinOrNoneAsync`    | `ValueTask<Option<TResult>>`               | selector `Func<T, CancellationToken, ValueTask<TResult>>` or `…ValueTask<Option<TResult>>>` |
| `NoneAsync`         | `ValueTask<bool>`                          | predicate `Func<T, CancellationToken, ValueTask<bool>>`                    |
| `PartitionAsync`    | `ValueTask<Partitions<T>>` or `ValueTask<TResult>` | predicate `Func<T, CancellationToken, ValueTask<bool>>`, optional result selector `Func<IReadOnlyList<T>, IReadOnlyList<T>, CancellationToken, ValueTask<TResult>>` |

```cs
Option<Order> firstOpen = await orders.FirstOrNoneAsync(
    async (order, cancellationToken) => await IsOpenAsync(order, cancellationToken),
    cancellationToken);

var (large, small) = await orders.PartitionAsync(async (order, _) => await IsLargeAsync(order));
```

`PartitionAsync` also has the `Either`- and `Result`-based forms of [Partition](./enumerable-extensions/filtering-and-partitioning.md#partition).
Their delegates, the `Either` selector and the result selectors, are synchronous only, so these overloads take no
cancellation token.

## AsyncSequence

`AsyncSequence` is the asynchronous twin of the [sequence constructors](./sequence/sequence.md) on `Enumerable`. It
produces an `IAsyncEnumerable<T>` where they produce an `IEnumerable<T>`.

| Constructor                                                      | Description                                                          |
|------------------------------------------------------------------|----------------------------------------------------------------------|
| `Return(element)`, `Return(params elements)`                     | A sequence of the given elements                                     |
| `FromNullable(element)`                                          | One element, or empty when the reference or `Nullable<T>` is `null`  |
| `Successors(first, successor)`                                   | Each element computed from the previous one by an asynchronous `Func<T, ValueTask<T>>`; endless, or finite with a `Func<T, ValueTask<Option<T>>>` successor, which stops at the first `None`. `first` may itself be an `Option<T>`. |
| `Cycle(element)`                                                 | The same element forever                                             |
| `CycleRange(source)`                                             | The elements of an `IAsyncEnumerable<T>` repeated forever            |
| `RepeatRange(source, count)`                                     | The elements of an `IAsyncEnumerable<T>` repeated `count` times      |
| `Concat(params sources)`, `Concat(IAsyncEnumerable<IAsyncEnumerable<T>>)`, `Concat(IEnumerable<IAsyncEnumerable<T>>)`, `Concat(IAsyncEnumerable<IEnumerable<T>>)` | One sequence after the other |

```cs
// Follow a paged API until it reports no next page.
IAsyncEnumerable<Page> pages = AsyncSequence.Successors(
    firstPage,
    async page => await client.NextPageOrNoneAsync(page.ContinuationToken));
```

`CycleRange` and `RepeatRange` return an `IAsyncBuffer<T>`, which is an `IAsyncEnumerable<T>` that is also
`IAsyncDisposable`: the source is enumerated once and buffered, and disposing the buffer disposes the source. The
same interface is returned by the asynchronous [Memoize](./enumerable-extensions/side-effects-and-evaluation.md#memoize). Use `await using`.

The `successor` delegate of `Successors` does not receive a cancellation token; the generator checks the token of the
enumeration between two elements instead.

## RetryAsync

[Retry](./functional-helpers/retry.md) blocks the thread with `Thread.Sleep` between attempts. `AsyncFunctional`
offers the same two families awaiting `Task.Delay` instead, with a `CancellationToken` that is checked before every
attempt and passed to `Task.Delay`, so a cancelled token stops the retrying even when the policy would allow more.

The `Option`-based family, where `None` means "not yet":

```cs
ValueTask<TResult> RetryAsync<TResult>(Func<ValueTask<Option<TResult>>> producer, CancellationToken cancellationToken = default)
ValueTask<TResult> RetryAsync<TResult>(Func<CancellationToken, ValueTask<Option<TResult>>> producer, CancellationToken cancellationToken = default)
ValueTask<Option<TResult>> RetryAsync<TResult>(Func<ValueTask<Option<TResult>>> producer, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask<Option<TResult>> RetryAsync<TResult>(Func<CancellationToken, ValueTask<Option<TResult>>> producer, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
```

The exception-based family, where `shouldRetry` decides which exceptions are worth another attempt. The synchronous
producers are named `RetryAsync`, the asynchronous ones `RetryAwaitAsync`:

```cs
ValueTask<TResult> RetryAsync<TResult>(Func<TResult> producer, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask RetryAsync(Action action, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask<TResult> RetryAwaitAsync<TResult>(Func<ValueTask<TResult>> producer, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask<TResult> RetryAwaitAsync<TResult>(Func<CancellationToken, ValueTask<TResult>> producer, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask RetryAwaitAsync(Func<ValueTask> action, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
ValueTask RetryAwaitAsync(Func<CancellationToken, ValueTask> action, Func<Exception, bool> shouldRetry, IRetryPolicy retryPolicy, CancellationToken cancellationToken = default)
```

Prefer the overloads whose producer receives the token: they can abort an attempt that is already in progress, not
only refrain from starting the next one.

```cs
Option<Response> response = await AsyncFunctional.RetryAsync(
    async token => await TrySendAsync(request, token),             // Func<CancellationToken, ValueTask<Option<Response>>>
    new ExponentialBackOffRetryPolicy(maxRetries: 5, firstDelay: TimeSpan.FromMilliseconds(200)),
    cancellationToken);
```

The retry policies are the same `IRetryPolicy` implementations as for the synchronous `Retry`, see
[Retry policies](./functional-helpers/retry.md#retry-policies).

## Awaiting an Option of a Task

An `Option<Task<T>>` is a common shape: an operation that may or may not have been started.

```cs
Option<Task<User>> pendingUser = cache.GetValueOrNone(id).Select(entry => entry.LoadAsync());
```

Getting an `Option<User>` out of it the long way means matching on the option, awaiting in the `Some` branch and
wrapping the result again. Funcky lets you `await` the option directly:

```cs
Option<User> user = await pendingUser;
```

`None` completes immediately with `None`; `Some(task)` awaits the task and wraps its result in `Some`. The awaiters exist
for `Option<Task>`, `Option<Task<T>>`, `Option<ValueTask>` and `Option<ValueTask<T>>`; the non-generic ones complete
with no value. `ConfigureAwait` is supported as well, so library code can write

```cs
Option<User> user = await pendingUser.ConfigureAwait(false);
```

The same conversion is available as a method, for use in a query or when the result is passed on without awaiting:
`option.Sequence()` turns an `Option<Task<T>>` into a `Task<Option<T>>`, and `option.Traverse(item => LoadAsync(item))`
does the `Select` and `Sequence` in one step. Both exist for `Task`, `ValueTask` and `IAsyncEnumerable`, and the
`Traverse`/`Sequence` pairs for `Result` and `Either` are in `ResultAsyncExtensions` and `EitherAsyncExtensions`.
Finally, `option.ToAsyncEnumerable()` yields the value as a one-element `IAsyncEnumerable<T>`, or nothing.

## Chaining tasks of an Option, Result or Either

*Since Funcky 4.1.0 (Funcky.Async 2.1.0 on frameworks older than .NET 10).*

Two asynchronous lookups where the second needs the value of the first are a classic `SelectMany`. Without help, the
types get in the way:

```cs
Task<Option<int>> FindCustomerIdAsync(string email) => ...
Task<Option<Customer>> LoadCustomerAsync(int id) => ...

Option<Customer> customer = (await (await FindCustomerIdAsync(email)).Traverse(LoadCustomerAsync)).Flatten();
```

`Select` and `SelectMany` on `Task<Option<T>>`, `Task<Result<T>>` and `Task<Either<TLeft, T>>` (and on the `ValueTask`
twins) make the same code a query, which may mix asynchronous and synchronous steps:

```cs
Option<Customer> customer = await (
    from id in FindCustomerIdAsync(email)
    from validId in CheckId(id)              // a synchronous Option<int>
    from loaded in LoadCustomerAsync(validId)
    select loaded);
```

The query stops at the first `None`, error or left value; the following steps are not called. A query may also start
with a plain `Option`, `Result` or `Either` and continue asynchronously, e.g. `from id in ParseId(text) from c in
LoadCustomerAsync(id) select c`. In method syntax the same overloads read
`FindCustomerIdAsync(email).SelectMany(LoadCustomerAsync)`.

The overloads, for each of the three monads `M`:

| Receiver        | `Select`                 | `SelectMany` with a selector returning                    |
|-----------------|--------------------------|-----------------------------------------------------------|
| `Task<M<T>>`      | `Func<T, TResult>`       | `Task<M<TResult>>` or `M<TResult>`                        |
| `ValueTask<M<T>>` | `Func<T, TResult>`       | `ValueTask<M<TResult>>` or `M<TResult>`                   |
| `M<T>`            | (the monad's own)        | `Task<M<TResult>>`, returning a `Task<M<TResult>>`        |

Each `SelectMany` also has the overload with a result selector that query syntax needs. A `Task` receiver takes `Task`
selectors and a `ValueTask` receiver `ValueTask` selectors; an async lambda fits either, because C# infers its task
type from the overload. The plain receiver only has the `Task` selector: next to a `ValueTask` overload, every
`option.SelectMany(async x => ...)` would be ambiguous. To continue a plain monad with a method that returns a
`ValueTask`, call `.AsTask()` on its result.

These are binds of the monad *inside* the task, not a monad for `Task<T>` itself: there is no `Select` on a plain
`Task<T>`, since `await` already composes tasks. Exceptions are not caught. A faulted task throws when the query is
awaited, as any `await` would. To turn an exception into a value, wrap the query in
[`Result.TryAsync`](./result.md), which takes a `Func<Task<T>>`:

```cs
Result<Option<Customer>> customer = await Result.TryAsync(() =>
    from id in FindCustomerIdAsync(email)
    from loaded in LoadCustomerAsync(id)
    select loaded);
```

A query over `ValueTask` needs an async lambda, `Result.TryAsync(async () => await query)`, or `.AsTask()`. A query
that is itself over `Result` gives a `Result<Result<T>>`, which `Flatten()` turns into one result after awaiting.
