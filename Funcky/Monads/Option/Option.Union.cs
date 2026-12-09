using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Funcky.Monads;

/// <content>An option is a union of its item and <see cref="Monads.None"/>: <c>option switch { T value => …, None => … }</c> is exhaustive.</content>
[Union]
public readonly partial struct Option<TItem> : Option<TItem>.IUnionMembers, IUnion
{
    /// <summary>The members through which the C# compiler treats <see cref="Option{TItem}"/> as a union of <typeparamref name="TItem"/>
    /// and <see cref="Monads.None"/>. They are implemented explicitly; use pattern matching or <c>Match</c> instead.</summary>
    public interface IUnionMembers
    {
        /// <summary>The current case, boxed. The compiler uses the non-boxing members below wherever it can.</summary>
        object? Value { get; }

        /// <summary>Always <see langword="true"/>: every option, including <c>default</c>, is one of the two cases.</summary>
        bool HasValue { get; }

        /// <summary>The union conversion from an item: <c>Option&lt;int&gt; option = 42;</c>.</summary>
        public static Option<TItem> Create(TItem item) => new(item);

        /// <summary>The union conversion from the empty case: <c>Option&lt;int&gt; option = default(None);</c>.</summary>
        public static Option<TItem> Create(None none) => default;

        bool TryGetValue([NotNullWhen(true)] out TItem? item);

        bool TryGetValue(out None none);
    }

    object? IUnionMembers.Value => _hasItem ? _item : Monads.None.Boxed;

    object? IUnion.Value => _hasItem ? _item : Monads.None.Boxed;

    bool IUnionMembers.HasValue => true;

    bool IUnionMembers.TryGetValue(out None none)
    {
        none = default;
        return !_hasItem;
    }
}
