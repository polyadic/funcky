#if ASYNC_SUPPORTED
using Xunit.Sdk;

namespace Funcky.Test.Monads.TaskBinds;

/// <summary>The generated binds on <see cref="Task{TResult}"/> and <see cref="ValueTask{TResult}"/> of the monads (#864).
/// Query syntax exercises the overloads with a result selector, method syntax the ones without.</summary>
public sealed class TaskBindTest
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task AQueryOverTaskOptionsMixesAsynchronousAndSynchronousSteps()
    {
        var result = await (
            from id in FindIdAsync("answer")
            from checkedId in Positive(id)
            let twice = checkedId * 2
            from name in FindNameAsync(twice)
            select $"{name}!");

        Assert.Some("item 84!", result);
    }

    [Fact]
    public async Task AQueryOverValueTaskOptionsMixesAsynchronousAndSynchronousSteps()
    {
        var result = await (
            from id in new ValueTask<Option<int>>(Option.Some(42))
            from checkedId in Positive(id)
            from name in new ValueTask<Option<string>>(Option.Some($"item {checkedId}"))
            select name);

        Assert.Some("item 42", result);
    }

    [Fact]
    public async Task AQueryCanStartSynchronouslyAndContinueAsynchronously()
    {
        var result = await (
            from id in Positive(42)
            from name in FindNameAsync(id)
            select name.ToUpperInvariant());

        Assert.Some("ITEM 42", result);
    }

    [Fact]
    public async Task MethodSyntaxBindsOptionsOnTasks()
    {
        Assert.Some(43, await FindIdAsync("answer").Select(id => id + 1));
        Assert.Some(43, await new ValueTask<Option<int>>(Option.Some(42)).Select(id => id + 1));
        Assert.Some("item 42", await FindIdAsync("answer").SelectMany(FindNameAsync));
        Assert.Some("item 42", await FindIdAsync("answer").SelectMany(async id => await FindNameAsync(id)));
        Assert.Some(42, await FindIdAsync("answer").SelectMany(Positive));
        Assert.Some(42, await FindIdAsync("answer").SelectMany(async id => Positive(id)));
        Assert.Some("item 42", await new ValueTask<Option<int>>(Option.Some(42)).SelectMany(async id => await FindNameAsync(id)));
        Assert.Some(42, await new ValueTask<Option<int>>(Option.Some(42)).SelectMany(Positive));
        Assert.Some("item 42", await Positive(42).SelectMany(FindNameAsync));
    }

    [Fact]
    public async Task NoneStopsTheQueryBeforeTheNextStep()
    {
        Assert.None(await (
            from id in FindIdAsync("unknown")
            from name in NotCalled<Option<string>>(id)
            select name));
        Assert.None(await (
            from id in FindIdAsync("answer")
            from checkedId in Positive(-id)
            from name in NotCalled<Option<string>>(checkedId)
            select name));
        Assert.None(await (
            from id in Positive(-1)
            from name in NotCalled<Option<string>>(id)
            select name));
        Assert.None(await new ValueTask<Option<int>>(Option<int>.None).SelectMany(id => NotCalledValueTask<Option<string>>(id)));
    }

    [Fact]
    public async Task AQueryOverTaskResultsStopsAtTheFirstError()
    {
        var valid = await (
            from value in Task.FromResult(Result.Ok(42))
            from doubled in Result.Ok(value * 2)
            from checkedValue in Task.FromResult(Result.Ok(doubled))
            select checkedValue);
        Assert.Ok(84, valid);

        var error = new InvalidOperationException("lookup failed");
        var failed = await (
            from value in Task.FromResult(Result<int>.Error(error))
            from next in NotCalled<Result<int>>(value)
            select next);
        Assert.Same(error, Assert.Error(failed));
    }

    [Fact]
    public async Task MethodSyntaxBindsResultsOnTasks()
    {
        Assert.Ok(43, await Task.FromResult(Result.Ok(42)).Select(value => value + 1));
        Assert.Ok(43, await new ValueTask<Result<int>>(Result.Ok(42)).SelectMany(value => Result.Ok(value + 1)));
        Assert.Ok(43, await new ValueTask<Result<int>>(Result.Ok(42)).SelectMany(async value => Result.Ok(value + 1)));
        Assert.Ok(43, await Result.Ok(42).SelectMany(value => Task.FromResult(Result.Ok(value + 1))));
        var startedSynchronously = await (
            from value in Result.Ok(42)
            from doubled in Task.FromResult(Result.Ok(value * 2))
            select doubled);
        Assert.Ok(84, startedSynchronously);
    }

    [Fact]
    public async Task AQueryOverTaskEithersStopsAtTheFirstLeftValue()
    {
        var right = await (
            from value in Task.FromResult(Either<string, int>.Right(42))
            from doubled in Either<string, int>.Right(value * 2)
            from checkedValue in Task.FromResult(Either<string, int>.Right(doubled))
            select checkedValue);
        Assert.Right(84, right);

        var leftFromTask = await (
            from value in Task.FromResult(Either<string, int>.Left("not found"))
            from next in NotCalled<Either<string, int>>(value)
            select next);
        Assert.Left("not found", leftFromTask);

        var leftFromSync = await (
            from value in Either<string, int>.Left("not found")
            from next in NotCalled<Either<string, int>>(value)
            select next);
        Assert.Left("not found", leftFromSync);
    }

    [Fact]
    public async Task MethodSyntaxBindsEithersOnTasks()
    {
        Assert.Right(43, await new ValueTask<Either<string, int>>(Either<string, int>.Right(42)).Select(value => value + 1));
        Assert.Right(43, await Task.FromResult(Either<string, int>.Right(42)).SelectMany(async value => Either<string, int>.Right(value + 1)));
        Assert.Right(43, await new ValueTask<Either<string, int>>(Either<string, int>.Right(42)).SelectMany(async value => Either<string, int>.Right(value + 1)));
        Assert.Right(43, await Either<string, int>.Right(42).SelectMany(value => Task.FromResult(Either<string, int>.Right(value + 1))));
        var mixed = await (
            from value in new ValueTask<Either<string, int>>(Either<string, int>.Right(42))
            from doubled in new ValueTask<Either<string, int>>(Either<string, int>.Right(value * 2))
            from same in Either<string, int>.Right(doubled)
            select same);
        Assert.Right(84, mixed);
    }

    [Fact]
    public async Task AFaultedTaskThrowsWhenAwaited()
    {
        var failing = Task.FromException<Option<int>>(new InvalidOperationException("database down"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () => await (
            from id in failing
            from name in FindNameAsync(id)
            select name));

        Assert.Equal("database down", exception.Message);
    }

    // A successful receiver whose asynchronous selector fails: the failure comes back through Traverse and Flatten unchanged,
    // and neither the result selector nor a later step runs.
    [Fact]
    public async Task ANoneFromAnAsynchronousSelectorEndsTheQuery()
    {
        Assert.None(await FindIdAsync("answer").SelectMany(_ => Task.FromResult(Option<int>.None)));
        Assert.None(await FindIdAsync("answer").SelectMany(_ => Task.FromResult(Option<int>.None), NotCalledResultSelector));
        Assert.None(await new ValueTask<Option<int>>(Option.Some(1)).SelectMany(_ => new ValueTask<Option<int>>(Option<int>.None)));
        Assert.None(await new ValueTask<Option<int>>(Option.Some(1)).SelectMany(_ => new ValueTask<Option<int>>(Option<int>.None), NotCalledResultSelector));
        Assert.None(await Option.Some(1).SelectMany(_ => Task.FromResult(Option<int>.None)));
        Assert.None(await Option.Some(1).SelectMany(_ => Task.FromResult(Option<int>.None), NotCalledResultSelector));
        Assert.None(await (
            from id in FindIdAsync("answer")
            from missing in Task.FromResult(Option<int>.None)
            from next in NotCalled<Option<int>>(missing)
            select next));
    }

    [Fact]
    public async Task AnErrorFromAnAsynchronousSelectorIsPassedOn()
    {
        var error = new InvalidOperationException("lookup failed");

        Assert.Same(error, Assert.Error(await Task.FromResult(Result.Ok(1)).SelectMany(_ => Task.FromResult(Result<int>.Error(error)), NotCalledResultSelector)));
        Assert.Same(error, Assert.Error(await new ValueTask<Result<int>>(Result.Ok(1)).SelectMany(_ => new ValueTask<Result<int>>(Result<int>.Error(error)), NotCalledResultSelector)));
        Assert.Same(error, Assert.Error(await Result.Ok(1).SelectMany(_ => Task.FromResult(Result<int>.Error(error)), NotCalledResultSelector)));
        Assert.Same(error, Assert.Error(await new ValueTask<Result<int>>(Result.Ok(1)).SelectMany(_ => new ValueTask<Result<int>>(Result<int>.Error(error)))));
    }

    [Fact]
    public async Task ALeftValueFromAnAsynchronousSelectorIsPassedOn()
    {
        Assert.Left("not found", await Task.FromResult(Either<string, int>.Right(1)).SelectMany(_ => Task.FromResult(Either<string, int>.Left("not found")), NotCalledResultSelector));
        Assert.Left("not found", await new ValueTask<Either<string, int>>(Either<string, int>.Right(1)).SelectMany(_ => new ValueTask<Either<string, int>>(Either<string, int>.Left("not found")), NotCalledResultSelector));
        Assert.Left("not found", await Either<string, int>.Right(1).SelectMany(_ => Task.FromResult(Either<string, int>.Left("not found")), NotCalledResultSelector));
        Assert.Left("not found", await Task.FromResult(Either<string, int>.Right(1)).SelectMany(_ => Task.FromResult(Either<string, int>.Left("not found"))));
    }

    // The tests above use completed tasks, which never suspend. These complete the receiver and the selector's task one after the
    // other, so each await really suspends; every step signals through its own completion source instead of relying on timing.
    [Fact]
    public async Task TheSelectorRunsOnlyAfterThePendingReceiverCompletes()
    {
        var receiver = new TaskCompletionSource<Option<int>>();
        var selected = new TaskCompletionSource<Option<string>>();
        var selectorCalled = new TaskCompletionSource<int>();

        var query = receiver.Task.SelectMany(
            id =>
            {
                selectorCalled.SetResult(id);
                return selected.Task;
            },
            (id, name) => $"{name} {id}");

        Assert.False(selectorCalled.Task.IsCompleted);
        Assert.False(query.IsCompleted);

        receiver.SetResult(Option.Some(42));
        Assert.Equal(42, await selectorCalled.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.False(query.IsCompleted);

        selected.SetResult(Option.Some("item"));
        Assert.Some("item 42", await query.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PendingValueTasksCompleteInOrder()
    {
        var receiver = new TaskCompletionSource<Option<int>>();
        var selected = new TaskCompletionSource<Option<string>>();
        var selectorCalled = new TaskCompletionSource<int>();

        var query = new ValueTask<Option<int>>(receiver.Task).SelectMany(id =>
        {
            selectorCalled.SetResult(id);
            return new ValueTask<Option<string>>(selected.Task);
        }).AsTask();

        Assert.False(selectorCalled.Task.IsCompleted);

        receiver.SetResult(Option.Some(42));
        Assert.Equal(42, await selectorCalled.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.False(query.IsCompleted);

        selected.SetResult(Option.Some("item 42"));
        Assert.Some("item 42", await query.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ADelayedFaultOfTheSelectorsTaskThrowsWhenTheQueryIsAwaited()
    {
        var receiver = new TaskCompletionSource<Option<int>>();
        var selected = new TaskCompletionSource<Option<string>>();
        var fault = new InvalidOperationException("database down");

        var query = receiver.Task.SelectMany(_ => selected.Task);
        var valueTaskQuery = new ValueTask<Option<int>>(receiver.Task).SelectMany(_ => new ValueTask<Option<string>>(selected.Task)).AsTask();
        var plainReceiverQuery = Option.Some(1).SelectMany(_ => selected.Task);

        receiver.SetResult(Option.Some(42));
        Assert.False(query.IsCompleted);
        selected.SetException(fault);

        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => query.WaitAsync(Timeout, TestContext.Current.CancellationToken)));
        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => valueTaskQuery.WaitAsync(Timeout, TestContext.Current.CancellationToken)));
        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => plainReceiverQuery.WaitAsync(Timeout, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task ADelayedFaultOfThePendingReceiverSkipsTheSelector()
    {
        var receiver = new TaskCompletionSource<Option<int>>();
        var fault = new InvalidOperationException("database down");

        var query = receiver.Task.SelectMany(id => NotCalled<Option<string>>(id));
        var syncQuery = new ValueTask<Option<int>>(receiver.Task).SelectMany(id => Positive(id)).AsTask();

        receiver.SetException(fault);

        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => query.WaitAsync(Timeout, TestContext.Current.CancellationToken)));
        Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(() => syncQuery.WaitAsync(Timeout, TestContext.Current.CancellationToken)));
    }

    private static Task<Option<int>> FindIdAsync(string key)
        => Task.FromResult(key == "answer" ? Option.Some(42) : Option<int>.None);

    private static Task<Option<string>> FindNameAsync(int id)
        => Task.FromResult(Option.Some($"item {id}"));

    private static Option<int> Positive(int value)
        => value > 0 ? value : Option<int>.None;

    private static Task<T> NotCalled<T>(int value)
        => throw new XunitException($"The next step was called with {value}.");

    private static ValueTask<T> NotCalledValueTask<T>(int value)
        => throw new XunitException($"The next step was called with {value}.");

    private static int NotCalledResultSelector(int item, int selected)
        => throw new XunitException($"The result selector was called with {item} and {selected}.");
}
#endif
