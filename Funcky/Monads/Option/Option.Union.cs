using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>An option is a union of <see cref="Some{TItem}"/> and <see cref="Monads.None"/>:
/// <c>option switch { Some&lt;int&gt;(var number) => …, None => … }</c> is exhaustive.</content>
[Union]
public readonly partial struct Option<TItem> : Option<TItem>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Option{TItem}"/> as a union of <see cref="Some{TItem}"/>
    /// and <see cref="Monads.None"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current case, boxed. The compiler uses the non-boxing members below wherever it can.</summary>
        object? Value { get; }

        /// <summary>Always <see langword="true"/>: every option, including <c>default</c>, is one of the two cases.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from the case with an item: <c>Option&lt;int&gt; option = new Some&lt;int&gt;(42);</c>.</summary>
        public static Option<TItem> Create(Some<TItem> some) => new(some.Value);

        /// <summary>The union conversion from the empty case: <c>Option&lt;int&gt; option = Option.None;</c>.</summary>
        public static Option<TItem> Create(None none) => default;

        bool TryGetValue(out Some<TItem> some);

        bool TryGetValue(out None none);
    }

    // The out value of a TryGetValue that returns false is never read, so it may be the default of a case type.
#pragma warning disable λ1009
    object? IUnionMembers.Value => BoxedValue;

    object? IUnion.Value => BoxedValue;

    bool IUnionMembers.HasValue => true;

    private object BoxedValue => _hasItem ? new Some<TItem>(_item) : Monads.None.Boxed;

    bool IUnionMembers.TryGetValue(out Some<TItem> some)
    {
        some = _hasItem ? new Some<TItem>(_item) : default;
        return _hasItem;
    }

    bool IUnionMembers.TryGetValue(out None none)
    {
        none = default;
        return !_hasItem;
    }
#pragma warning restore λ1009
}
