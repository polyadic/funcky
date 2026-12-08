using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>An either is a union of its two sides: <c>either switch { TLeft left => …, TRight right => … }</c> is exhaustive. When both sides have the same type, a type pattern cannot tell them apart and always tests the left side; use
/// <c>Match</c> there. For the same reason a value converts to such an either only through
/// <see cref="Left"/> or <see cref="Right"/>.</content>
[Union]
public readonly partial struct Either<TLeft, TRight> : Either<TLeft, TRight>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Either{TLeft, TRight}"/> as a union of
    /// <typeparamref name="TLeft"/> and <typeparamref name="TRight"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current side, boxed, or <see langword="null"/> for a <c>default</c> either.</summary>
        object? Value { get; }

        /// <summary><see langword="false"/> only for a <c>default</c> either, which is in no case.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from a left value: <c>Either&lt;string, int&gt; either = "error";</c>.</summary>
        public static Either<TLeft, TRight> Create(TLeft left) => Left(left);

        /// <summary>The union conversion from a right value: <c>Either&lt;string, int&gt; either = 42;</c>.</summary>
        public static Either<TLeft, TRight> Create(TRight right) => Right(right);

        bool TryGetValue([NotNullWhen(true)] out TLeft? left);

        bool TryGetValue([NotNullWhen(true)] out TRight? right);
    }

    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => _side != Side.Uninitialized;

    private object? BoxedValue
        => _side switch
        {
            Side.Left => _left,
            Side.Right => _right,
            _ => null,
        };

    bool IUnionMembers.TryGetValue([NotNullWhen(true)] out TLeft? left)
    {
        left = _side == Side.Left ? _left : default;
        return _side == Side.Left;
    }

    bool IUnionMembers.TryGetValue([NotNullWhen(true)] out TRight? right)
    {
        right = _side == Side.Right ? _right : default;
        return _side == Side.Right;
    }
}
