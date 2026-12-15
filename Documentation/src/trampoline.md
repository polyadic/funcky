# Trampoline

*Since Funcky 4.1.0.*

C# does not eliminate tail calls. A recursive function that goes a few ten thousand levels deep throws a
`StackOverflowException`, which cannot be caught and ends the process. A `Trampoline<T>` runs the same recursion in a
loop: instead of calling itself, the function *returns* its next step, and `Run` executes the steps one after another
with a constant stack depth.

## Tail recursion

```cs
static Trampoline<long> Sum(IReadOnlyList<long> values, int index, long accumulator)
    => index == values.Count
        ? Trampoline.Done(accumulator)
        : Trampoline.Call(() => Sum(values, index + 1, accumulator + values[index]));

long total = Sum(millionValues, 0, 0).Run();
```

* `Trampoline.Done(value)` ends the computation with its result.
* `Trampoline.Call(() => …)` is the recursive call, wrapped in a lambda so that it happens in the loop of `Run`, not on
  the stack of the caller.
* `Run()` executes the computation and returns the result.

Mutual recursion works the same way: `IsEven` returns `Trampoline.Call(() => IsOdd(n - 1))` and vice versa.

## Recursion that is not a tail call

When the result of the recursive call is still needed, combine the steps with `Select` and `SelectMany`, or with query
syntax. These are stack-safe as well, however deep the recursion and however long the chain:

```cs
static Trampoline<int> Fibonacci(int n)
    => n < 2
        ? Trampoline.Done(n)
        : from previous in Trampoline.Call(() => Fibonacci(n - 1))
          from beforePrevious in Trampoline.Call(() => Fibonacci(n - 2))
          select previous + beforePrevious;

static Trampoline<int> Depth(Tree tree)
    => tree is Node node
        ? Trampoline.Call(() => Depth(node.Left)).Select(depth => depth + 1)
        : Trampoline.Done(0);
```

`Run` unwinds a chain of `SelectMany` one level per step: a bind whose source is a bind itself is re-associated,
`(m >>= f) >>= g` to `m >>= (x => f(x) >>= g)`, so neither a deep recursion nor a long chain built in a loop needs stack.

A trampoline describes a computation and holds no result: every `Run` executes it again.

## What it costs

Every step allocates: the lambda passed to `Call`, its closure and a node, and `Select`/`SelectMany` add a few more.
Measured with .NET 10 in Release mode, summing one million numbers:

| Implementation                         | Time per element | Allocated per element |
|----------------------------------------|-----------------:|----------------------:|
| `for` loop                             | ~1.3 ns          | 0 B                   |
| Plain recursion (only 10 000 deep, more overflows) | ~5.7 ns | 0 B                |
| Trampoline, tail call                  | ~25–40 ns        | 128 B                 |
| Trampoline, not a tail call (`Select`) | ~2 µs            | 520 B                 |

A tail-recursive trampoline is short-lived garbage: each step is collected right away. Recursion that is not a tail call
keeps every pending level alive until the innermost one returns, exactly like stack frames would, but on the heap and
larger. At a million levels that is half a gigabyte, and about two thirds of the time is spent in the garbage collector.

So:

* Use a trampoline where the recursive form is the clearer one and the depth is unbounded or large: walking a deep
  structure, an interpreter, mutually recursive state machines, a parser.
* Write a loop where the loop is just as clear and the code is hot. A tail-recursive function turns into a loop
  mechanically.
* Recursion whose depth is small and known (a balanced tree, a few hundred levels) needs neither.

## No async variant

There is no `AsyncTrampoline`. An async method that recurses with a real `await` does not grow the stack: every
`await` that suspends returns to the caller, and the continuation starts on a fresh stack. Only an async recursion that
always completes synchronously can overflow, and that one can be written as a trampoline that is awaited once.
