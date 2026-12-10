using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>An either is a union of <see cref="Left{TLeft}"/> and <see cref="Right{TRight}"/>:
/// <c>either switch { Left&lt;string&gt;(var error) => …, Right&lt;int&gt;(var number) => … }</c> is exhaustive, also when both sides have the same type.</content>
[Union]
public readonly partial struct Either<TLeft, TRight> : Either<TLeft, TRight>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Either{TLeft, TRight}"/> as a union of
    /// <see cref="Left{TLeft}"/> and <see cref="Right{TRight}"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current side, boxed, or <see langword="null"/> for a <c>default</c> either.</summary>
        object? Value { get; }

        /// <summary><see langword="false"/> only for a <c>default</c> either, which is in no case.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from the left case: <c>Either&lt;string, int&gt; either = Either.Left("error");</c>.</summary>
        public static Either<TLeft, TRight> Create(Left<TLeft> left) => new(left.Value);

        /// <summary>The union conversion from the right case: <c>Either&lt;string, int&gt; either = Either.Right(42);</c>.</summary>
        public static Either<TLeft, TRight> Create(Right<TRight> right) => new(right.Value);

        bool TryGetValue(out Left<TLeft> left);

        bool TryGetValue(out Right<TRight> right);
    }

    // The out value of a TryGetValue that returns false is never read, so it may be the default of a case type.
#pragma warning disable λ1009
    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => _side != Side.Uninitialized;

    private object? BoxedValue
        => _side switch
        {
            Side.Left => new Left<TLeft>(_left),
            Side.Right => new Right<TRight>(_right),
            _ => null,
        };

    bool IUnionMembers.TryGetValue(out Left<TLeft> left)
    {
        left = _side == Side.Left ? new Left<TLeft>(_left) : default;
        return _side == Side.Left;
    }

    bool IUnionMembers.TryGetValue(out Right<TRight> right)
    {
        right = _side == Side.Right ? new Right<TRight>(_right) : default;
        return _side == Side.Right;
    }
#pragma warning restore λ1009
}
