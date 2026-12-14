#if ASYNC_SUPPORTED
using Xunit.Sdk;

namespace Funcky.Test.Monads.TaskBinds;

/// <summary>The generated binds on <see cref="Task{TResult}"/> and <see cref="ValueTask{TResult}"/> of the monads (#864).
/// Query syntax exercises the overloads with a result selector, method syntax the ones without.</summary>
public sealed class TaskBindTest
{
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
}
#endif
