# Upgrade Guide

This chapter is the one place to look when you move a project from one major version of Funcky to the next. Each
section lists what changed, what you have to do about it, and which analyzer code fix does the work for you. The
[changelog](./changelog.md) has the full list of changes per release; this chapter only covers the ones that break a
build or change behaviour.

The sections are ordered newest first.

## Within the 4.x line

* **4.1.0 (Funcky.Analyzers 3.1.0):** with `ReferenceHandler.Preserve`, the JSON converters of `Option`, `Result` and
  `Either` throw a `NotSupportedException` for a payload that would carry reference metadata: an object, a collection,
  a struct with members or an `object`. They used to write `$id` values that repeated ids of the enclosing document,
  so the JSON could not be read back. Payloads with a converter of their own, such as numbers, strings and dates, keep
  working. Use `ReferenceHandler.IgnoreCycles` (on .NET 8 and newer) or no reference handler for documents that
  contain monads with such payloads; the netstandard assets treat every reference handler as preserving. See
  [serializing an Option](./option.md#serializing-to-json).
* **Funcky.Analyzers 3.1.0** adds the warning [λ1019](./analyzer-rules/λ1019.md) for a discarded monad that holds a
  disposable, e.g. `_ = Option.Some(File.OpenRead(path));`. The built-in analyzers now suppress CA2000 and
  IDisposableAnalyzers warnings where a disposable is handed to a monad, so `#pragma` or `[SuppressMessage]` entries
  written for those false positives can go; see [suppressions](./analyzer-rules/analyzer-rules.md#suppressions).

## From 3.x to 4.0

Funcky 4.0.0 ships together with Funcky.Async 2.0.0, Funcky.Xunit 3.0.0, Funcky.Xunit.v3 2.0.0, Funcky.Analyzers
3.0.0 and the final Funcky.DiscriminatedUnion 1.3.0. It removes everything that 3.8.0 obsoleted, drops the target
frameworks that are out of support, and builds on the .NET 11 SDK.

### Prepare on 3.8.0, then upgrade

There is no 3.9 release to carry obsoletions, so the upgrade has two steps, and the first one happens before you touch
the version number:

1. Update to Funcky 3.8.0 (Funcky.Async 1.6.0, Funcky.Xunit 2.3.0, Funcky.Xunit.v3 1.1.0, Funcky.Analyzers 2.1.0)
   and reference Funcky.Analyzers if you do not already.
2. In `.editorconfig`, raise the rules that point at the classic forms to a warning, so that their code fixes apply:

   ```ini
   dotnet_diagnostic.λ1201.severity = warning   # text.ParseInt32OrNone() -> int.ParseOrNone(text), optional
   dotnet_diagnostic.λ1202.severity = warning   # Sequence.Return(x) -> Enumerable.Return(x)
   dotnet_diagnostic.λ1203.severity = warning   # FunctionalAssert.Some(x, o) -> Assert.Some(x, o)
   ```

3. Apply the code fixes with the fix-all scope *solution*: λ1202, λ1203, and the fixes for the two obsoletion warnings
   (CS0618) on `Option.FromBoolean` and on the `…Await` / `…AwaitAsync` async operators. One pass per fix migrates
   every call site. λ1201 is optional; the `string` form stays in 4.0.
4. Build, fix what is left by hand (the few cases listed below), then move to 4.0.0.

If you skip the preparation, the same code fixes still fire on 4.0.0, now on the compile errors the removed members
leave behind (CS0117 for `Option.FromBoolean`, CS1061 for the async operators); λ1202 and λ1203 are gone in
Funcky.Analyzers 3.0.0, so `Sequence` and `FunctionalAssert` calls have to be rewritten by hand in that order.

### Target frameworks and SDK

* **Removed target frameworks:** `net7.0`, `net6.0`, `net5.0` and `netcoreapp3.1`, all out of Microsoft's support. Funcky
  ships `net11.0`, `net10.0`, `net9.0`, `net8.0`, `netstandard2.1` and `netstandard2.0`; Funcky.Async drops its `net5.0`
  asset; Funcky.Xunit and Funcky.Xunit.v3 replace their `net6.0` asset with `net8.0`. A project on a removed framework
  still restores, but gets the `netstandard2.1` asset (or `netstandard2.0` below .NET Core 3.0), which lacks the members
  that need a newer base class library: the generic math and `IParsable` based parsers, `DateOnly`/`TimeOnly`, the
  trimming annotations. Retarget to .NET 8 or newer.
* **Analyzers need Roslyn 4.14:** the built-in analyzers and Funcky.Analyzers 3.0.0 ship a single `roslyn4.14` asset,
  which loads on Visual Studio 2022 17.14 and on the .NET SDK 9.0.300 or newer, so on every .NET 10 SDK. An older SDK
  silently skips the analyzers; the library itself keeps working on it.
* **Extension members need the C# 14 compiler:** the `Assert.Some` assertions, the `Enumerable.Return` constructors and
  the static `int.ParseOrNone` parsers are static extension members. They exist as plain static methods on an older
  compiler (`EnumerableExtensions.Return(x)`, `Int32ParseExtensions.ParseOrNone(text)`), but the .NET 10 SDK is the
  practical baseline for Funcky 4.

### Removed members

| Removed | Use instead | Code fix |
|---------|-------------|----------|
| `Option.FromBoolean(condition)`, `FromBoolean(condition, value)`, `FromBoolean(condition, () => value)` | `condition.Then(Unit.Value)`, `condition.Then(value)`, `condition.Then(() => value)` | Funcky.Analyzers, on CS0618 (3.8.0) and CS0117 (4.0.0) |
| `Funcky.Sequence.Return`, `Successors`, `Cycle`, `CycleRange`, `CycleMaterialized`, `RepeatRange`, `RepeatMaterialized`, `FromNullable`, `Concat` | The same names as static extension members of `System.Linq.Enumerable`: `Enumerable.Return(42)`, declared in `Funcky.Extensions.EnumerableExtensions` | λ1202 on 3.8.0 only |
| `Funcky.FunctionalAssert.Some`, `None`, `Ok`, `Error`, `Left`, `Right` (Funcky.Xunit 3.0.0, Funcky.Xunit.v3 2.0.0) | The same names as static extension members of xunit's `Assert`: `Assert.Some(42, option)`, declared in `Funcky.Extensions.AssertExtensions` | λ1203 on the last 2.x release only |
| `…Await` and `…AwaitWithCancellation` operators (`AdjacentGroupBy`, `Chunk`, `ExclusiveScan`, `InclusiveScan`, `Inspect`, `WhereSelect`) and the `…AwaitAsync` / `…AwaitWithCancellationAsync` terminal aggregations (`AverageOrNone`, `FirstOrNone`, `LastOrNone`, `SingleOrNone`, `MaxOrNone`, `MinOrNone`, `None`, `Partition`) | The single name with a `(item, cancellationToken)` delegate: `xs.Inspect((x, _) => …)` | Funcky.Analyzers, on CS0618 (3.8.0) and CS1061 (4.0.0) |

The async code fix is mechanical: `…AwaitWithCancellation` and `…AwaitWithCancellationAsync` calls are renamed and the
delegate is left alone; `…Await` and `…AwaitAsync` calls are renamed and every lambda gets a discarded token parameter,
`x => …` becomes `(x, _) => …`; a method group or a delegate value becomes a forwarding lambda, `xs.InspectAwait(Log)`
becomes `xs.Inspect((x, _) => Log(x))`. Two shapes get no fix and need a hand: a delegate produced by an expression that
would change meaning when evaluated per element (`xs.InspectAwait(CreateInspector())`, store it in a local first), and
anonymous methods in the `delegate (x) { … }` syntax (convert them to lambdas). `RetryAwaitAsync` in `AsyncFunctional`
is a different method that happens to share the infix and stays.

The failure message label of the assertions changes with the removal of `FunctionalAssert`: `FunctionalAssert.Some()
Failure` becomes `Assert.Some() Failure`, matching xunit's own `Assert.Equal() Failure`. A test that asserts on the
message text needs the new label.

### `Result.Match` and `Result.Switch` take the error case first

`Match(ok, error)` is now `Match(error, ok)`, and `Switch(ok, error)` is `Switch(error, ok)`, consistent with
`Option.Match(none, some)` and `Either.Match(left, right)`. Both methods carry `[UseWithArgumentNames]`, so a call that
follows [λ1003](./analyzer-rules/λ1003.md) and names its arguments is unaffected. A positional call fails to compile
after the upgrade, because the two delegates have different parameter types: swap its arguments. The `Match` rules of
Funcky.Analyzers (λ1005 to λ1007 and λ1011) tell the two arguments apart by parameter name and work with either order.

### Funcky.Async 2.0 and System.Linq.Async

Funcky.Async 2.0.0 no longer depends on System.Linq.Async but on
[System.Linq.AsyncEnumerable](https://www.nuget.org/packages/System.Linq.AsyncEnumerable) `[10.0.6, 12)`, the package
that is the `IAsyncEnumerable` LINQ of the .NET 10 base class library, so the operators have the same shapes on every
framework. Two members that only bridged System.Linq.Async 5 and 6 are gone: `Chunk(size)` without a result selector
(System.Linq.AsyncEnumerable provides it, yielding `T[]`), and `AdjacentGroupBy` now returns
`IAsyncEnumerable<IGrouping<TKey, T>>` instead of `IAsyncGrouping` on every framework.

A project that still references System.Linq.Async 5 or 6 next to Funcky.Async 2.0.0 gets a type clash (CS0433) on
`System.Linq.AsyncEnumerable`. Upgrade that reference to System.Linq.Async 7, which forwards to the same package, or
drop it. A project that cannot stays on Funcky.Async 1.x, which receives no new features.

### Option, Either and Result are unions

With C# 15 the three monads are unions of case types, so a `switch` can name their cases and is checked for
exhaustiveness:

| Monad | Cases | Example |
|-------|-------|---------|
| `Option<T>` | `Some<T>`, `None` | `option switch { Some<int>(var n) => …, None => … }` |
| `Either<L, R>` | `Left<L>`, `Right<R>` | `either switch { Left<string>(var error) => …, Right<int>(var n) => … }` |
| `Result<T>` | `Ok<T>`, `Error` | `result switch { Ok<int>(var n) => …, Error(var exception) => … }` |

Each case is its own type, so the cases stay apart even when the payload types overlap, as in `Either<int, int>` or
`Result<Exception>`. The monads stay structs with the same size, and matching allocates nothing. C# 15 cannot infer
the type arguments of a case in a pattern yet, so `Some<int>(var n)` has to name them; `Match` remains the short
form. Most code keeps compiling unchanged. Watch for these changes:

* **New types in `Funcky.Monads`:** `Some<T>`, `None`, `Left<L>`, `Right<R>`, `Ok<T>` and `Error`, plus the static
  class `Either`. They can clash with types of the same name in your code or in other libraries you import, for
  example ASP.NET Core's `Microsoft.AspNetCore.Http.HttpResults.Ok<T>`. Qualify one of them or use an alias.
  In a file with `using static Funcky.Monads.Option;` the name `None` means both the `Option.None` value and the case
  type, so a `None =>` pattern arm is ambiguous (CS0229). Write `Funcky.Monads.None =>`, or drop the `using static`.
* **New constructors.** `Option.None`, `Either.Left(value)`, `Either.Right(value)` and `Result.Error(exception)`
  create a case that converts to the monad with any type for the missing type argument:
  `return found ? Either.Right(order) : Either.Left(error);`. The cases are invariant, so a value of a derived type
  needs the base type as the type argument: `Either.Left<OrderError>(new OutOfStock(…))`.
* **Type patterns test the cases.** A type pattern on a monad must name a case. `option is Option<int>` on a value
  whose static type is already `Option<int>` is the error CS8121 now, because `Option<int>` is not a case of itself.
  Drop such a test, it was always true. On an `object`, `value is Option<int>` still tests the type.
* **`is object`, `is { }` and `is not null` match `None`.** On a union these patterns only ask whether the value is
  in a case, and `None` is a case, so they are `false` only for a `default` `Either` or `Result`. The same goes for an
  `object x` arm in a `switch`. Test for a value with `is Some<int>(var n)`, `is [var n]` or `Match`.

### Adopting the C# 15 patterns

Nothing forces you to touch working code: `Match`, `Switch` and the list pattern `[var n]` keep working. Some places
read better with the new syntax, though:

* **A `Match` with short arms that ends an expression.** When the result of `Match` is assigned or returned, a
  `switch` expression names the cases instead of the parameters, and the compiler checks that it is exhaustive:

  ```cs
  // Match
  string message = "42".ParseInt32OrNone().Match(
      none: "That was not a number",
      some: n => $"You entered {n}");

  // switch expression, C# 15
  string message = "42".ParseInt32OrNone() switch
  {
      Some<int>(var n) => $"You entered {n}",
      None => "That was not a number",
  };
  ```

  Keep `Match` inside a fluent chain, where the next call would need the `switch` in parentheses, where an arm is
  just a method group such as `ok: Created`, and where the case would need a long type argument such as
  `Right<IReadOnlyList<Transaction>>`.
* **A cast inside `Match` or `Switch`.** A pattern inside the case tests the type of the error or the left value:
  `case Error(DeserializedException error):` instead of `error => ((DeserializedException)error).TypeName`, and
  `Error(OutOfStockException outOfStock) => …` next to an `Error(var exception) => …` arm.
* **`Either<L, R>.Left(…)` and `Result<T>.Error(…)` in a return statement.** `Either.Left(error)` and
  `Result.Error(exception)` take the missing type argument from the return type, just as `Option.None` does:
  `return found ? Option.Some(item) : Option.None;`. In a conditional, make the other branch a monad or a case as
  well: if `item` is an `object`, `found ? item : Option.None` has the type `object`, boxes the `None`, and converts
  to `Some(None)`.
* **Hand-written sum types.** An abstract base with a private constructor, nested derived types and a `Match`
  method becomes a `closed` class or record and a `switch`, as shown for
  [Funcky.DiscriminatedUnion](#funckydiscriminatedunion-is-retired) below.

`Match` stays the only choice for a project compiled with an older language version and for `EitherOrBoth`, which
is not a union.

### JSON serialization

`Option<T>`, `Either<L, R>` and `Result<T>` now have System.Text.Json converters that work with reflection, a source
generated `JsonSerializerContext` and native AOT. On .NET 11 the types carry them, so they serialize without any
registration. On older frameworks register them, as described for [Option](./option.md#serializing-to-json). Check
what you send over the wire:

* **`Option<T>`** keeps its format: `Some` writes the value, `None` writes `null`. If you registered
  `OptionJsonConverter` you can keep the registration (on .NET 11 you can also remove it). If you did not, your JSON
  on .NET 11 changes from `{}` to the value.
* **`Either<L, R>`** writes `{"Left":…}` or `{"Right":…}` instead of `{}`.
* **`Result<T>`** writes `{"Ok":…}` or `{"Error":{"Type":"…","Message":"…"}}` instead of `{}`. Reading an error gives
  a [`DeserializedException`](./result.md#serializing-to-json), never the original exception type.

The property names follow `PropertyNamingPolicy`, so `JsonSerializerDefaults.Web` writes `left`, `ok`, `error` and so
on. A source generated context needs the payload types as well, for example `[JsonSerializable(typeof(int))]` next to
the type holding an `Option<int>`.

### Analyzer rules

Funcky.Analyzers 3.0.0 retires [λ1202](./analyzer-rules/analyzer-rules.md#removed-rules) and λ1203, because the forms
they pointed away from no longer exist; their numbers stay reserved. λ1201 stays as an opt-in style rule, because both
parse forms remain. The C# 14 language gate of the `λ12xx` rules is gone: Funcky 4 assumes the .NET 10 SDK, whose
compiler always binds the extension forms.

Two rules report again what they missed since 3.8.0, so expect new diagnostics after the upgrade: λ1004 finds
`JoinToString(string.Empty)` and λ1012 finds `FirstOrDefault` & co. followed by a null check. Both stayed silent
because the members they look for had become members of extension blocks. The built-in λ1009 no longer reports
`default(…)` in generated code, so a positional record with an `Either` or a `Result` in a System.Text.Json source
generated context compiles again.

### Funcky.DiscriminatedUnion is retired

[Funcky.DiscriminatedUnion](https://github.com/polyadic/funcky-discriminated-union) receives no further changes after
its final version 1.3.0. C# has native `union` types and `closed` hierarchies since .NET 11, which cover what the
generator did: a `closed` base and a `switch` over its cases, which the compiler checks for exhaustiveness. A missing
case is the compiler warning CS8509 instead of a generated `Match` parameter you cannot omit.

```cs
// Funcky 3.x with Funcky.DiscriminatedUnion
[DiscriminatedUnion]
public abstract partial record Shape
{
    public sealed partial record Circle(double Radius) : Shape;
    public sealed partial record Rectangle(double Width, double Height) : Shape;
}

var area = shape.Match(
    circle: c => Math.PI * c.Radius * c.Radius,
    rectangle: r => r.Width * r.Height);

// Funcky 4 on .NET 11: a closed hierarchy and a switch expression
public closed record Shape
{
    public sealed record Circle(double Radius) : Shape;
    public sealed record Rectangle(double Width, double Height) : Shape;
}

var area = shape switch
{
    Shape.Circle c => Math.PI * c.Radius * c.Radius,
    Shape.Rectangle r => r.Width * r.Height,
};
```

A `closed` hierarchy is implicitly abstract and its derived types must live in the same assembly, which is what the
generator enforced as well. See [#900](https://github.com/polyadic/funcky/issues/900).

#### Migrate with the code fixes

Version 1.3.0 ships two analyzers with code fixes next to the generator. They load with the .NET 11 SDK (or a Visual
Studio with the same compiler) and report for C# 15 only. Older SDKs keep running just the generator.

1. Update Funcky.DiscriminatedUnion to 1.3.0.
2. Apply **FDU0001** to every `[DiscriminatedUnion]`, with the lightbulb (Fix all works) or from the command line:
   `dotnet format analyzers --diagnostics FDU0001 --severity info`. It declares the base `closed` instead of
   `abstract` and writes into the type what the generator produced: `Match` and `Switch` as a `switch` over the
   cases, with the same signatures, the `Partition` extension if you set `GeneratePartitionExtension`, and the
   `[JsonDerivedType]` attributes the generator added (see below). Callers, including those in other assemblies, keep
   compiling and the behaviour does not change. Where `#if` decides about the attribute or a case, or a target
   framework of a multi-targeting project does not support `closed`, the diagnostic stays without a fix.
3. Apply **FDU0002** to the calls: `dotnet format analyzers --diagnostics FDU0002 --severity info`. It turns `Match`
   into a `switch` expression and `Switch` into a `switch` statement. Where the result would not be equivalent, for
   example a `Match` lambda with more than a `return` or a handler that `Match` evaluated up front but a `switch`
   would skip, the diagnostic stays without a fix and you rewrite that call by hand. The
   [readme](https://github.com/polyadic/funcky-discriminated-union#call-sites) lists these cases.
4. Once nothing calls the written-out `Match` and `Switch` any more, delete them and remove the package reference.

Run them in this order: FDU0002 only reports on a `closed` type, so the declarations come first. Between the steps
everything compiles, so you can migrate one type, or one call site, at a time.

One behaviour changes with FDU0002: on a `null` receiver, `Match` and `Switch` threw a `NullReferenceException`. The
`switch` expression throws a `SwitchExpressionException` instead, and the `switch` statement does nothing. With
nullable reference types enabled, the compiler warns about receivers that may be `null`.

`closed` needs `System.Runtime.CompilerServices.IsClosedTypeAttribute`, which only .NET 11 provides. A project that
targets an older framework with `LangVersion` 15 gets FDU0001 without a fix until it adds a polyfill of that attribute
(and of `CompilerFeatureRequiredAttribute` below .NET 7). The
[readme](https://github.com/polyadic/funcky-discriminated-union#older-target-frameworks) has the snippet. Projects that
stay on an older compiler keep using the generator.

#### Migrate by hand

Without the code fixes, mind what the generator did beyond `Match`:

* **`[JsonDerivedType]`:** once a union has a `[JsonPolymorphic]` or any `[JsonDerivedType]` attribute, the generator
  adds a `[JsonDerivedType(typeof(Case), "Case")]` for every case you did not list. Without the generator this still
  compiles, but serializing an unlisted case fails at runtime. List every case explicitly, with the case name as the
  discriminator to keep your JSON as it is.
* **`Switch`** becomes a `switch` statement with one `case` per case and a `break`.
* **`Flatten`:** `Match` took the cases at any depth. Declare the abstract types in between `closed` as well,
  otherwise a `switch` over the base is not exhaustive. When a case derives from another case, put the derived one
  first: the `switch` takes the first arm that matches, `Match` dispatched to the most derived one.
* **`GeneratePartitionExtension`:** there is no replacement. If you call `Partition` on a sequence of your union, write
  it by hand: one list per case, filled in a `foreach` with a `switch`.
* **`NonExhaustive`** made `Match` and `Switch` `internal`, so other assemblies could not rely on the set of cases.
  A `closed` type is exhaustive in every assembly: a case you add later is a CS8509 warning in their `switch`
  expressions. Where that must not matter, those `switch` expressions need a discard arm.
* **`MatchResultTypeName`** only renamed the type parameter of `Match`. A `switch` has none, so it has no equivalent.

## From 2.x to 3.0

Funcky 3.0.0 shipped together with Funcky.Async 1.0.0 and Funcky.Xunit 2.0.0.

1. Update to the latest 2.x version of Funcky (2.7.1) and fix all warnings. Every API that 3.0 removes is obsolete
   there: `ObjectExtensions.ToEnumerable`, `RequireClass` and `RequireStruct` in `Funcky.GenericConstraints`, all `Try…`
   APIs (`TryGetValue`, `TryParse…`, which use the `…OrNone` suffix instead), `Sequence.Generate` (superseded by
   `Sequence.Successors`) and `CartesianProduct`.
2. Update to Funcky 3.0.
3. Run `dotnet format analyzers`. This migrates `Option<T>.None()` to the `Option<T>.None` property for you (rule λ0002,
   removed again once the method was gone). The command sometimes fails while loading your project(s); `--no-restore`
   might help with that.
4. Build and fix the remaining compilation failures:
   * The `Match` overloads taking an `Action` are renamed to `Switch`.
   * `EnumerableExtensions.ForEach` returns `Unit`.
   * Many parameter names and generic type names were unified across Funcky; a call that names its arguments may need
     the new names.
   * All `Action` extensions moved to `ActionExtensions`, `EitherOrBoth` to the `Funcky` namespace, the retry policies
     to `Funcky.RetryPolicies`.
   * `Partition` returns a `Partitions` struct instead of a tuple.
   * The parse extensions use BCL type names (`ParseInt32OrNone` instead of `ParseIntOrNone`) and the parameter names
     and nullability of the BCL.
   * `Result<T>`, `Either<L, R>` and `Reader<E, R>` disallow `null` values, as `Option<T>` always did.
   * The materializing `IEnumerable<T>` extensions (`Materialize`, `Chunk`, `Partition`, `Shuffle`, `SlidingWindow`,
     `Split`, `Transpose`, `Sequence.Return`) return `IReadOnlyList<T>` or `IReadOnlyCollection<T>`.
5. You might need to re-run `dotnet format analyzers` after fixing other errors.
6. **Important:** check whether you serialize an `Option` with `System.Text.Json`. The implicit converter is gone; you
   need to register the [`OptionJsonConverter`](./option.md) yourself. You get no compile error for this, only a runtime
   failure, so test it.
7. Everything related to `IAsyncEnumerable` and `Task` moved to the new **Funcky.Async** package:
   `AsyncEnumerableExtensions`, `Functional.RetryAsync` (now `AsyncFunctional.RetryAsync`), and the `Option<Task>` and
   `Option<ValueTask>` awaiters. Add the package reference where you use them.

## Within the 3.x line

Minor releases do not break a build, but two of them changed what you see from the analyzers:

* **3.7.0 (Funcky.Analyzers 2.0.0):** λ1009 "Do not use `default` to instantiate this type" and λ1010 "An option has
  either zero or one elements" moved from Funcky.Analyzers into the analyzers built into Funcky, so every consumer gets
  them; a project that references an older Funcky.Analyzers next to Funcky 3.7.0 reports λ1009 twice until it updates.
  The diagnostic category of every rule changed from `Funcky` to `Funcky.Correctness` (built-in) or `Funcky.Style`
  (Funcky.Analyzers), which matters to `.editorconfig` entries that configure a category. Funcky.Analyzers 2.0.0 dropped
  its Roslyn 4.0 asset.
* **3.8.0:** the extension methods of Funcky, Funcky.Async and Funcky.Xunit became C# 14 extension members, and the
  extension forms that 4.0 makes the only ones arrived next to the classic API: `Enumerable.Return`, `Assert.Some`,
  `int.ParseOrNone`. Funcky.Analyzers 2.1.0 ships λ1201 to λ1203 to move to them; see the 4.0 section above.
