using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using MonadicTypes.Cases;

namespace MonadicTypes;

[Union]
public readonly partial record struct Option<T> : IUnion, Option<T>.IUnionMembers
{
    // On .NET 11 an option is also a C# union of Some<T> and None, so a switch
    // over the case types is checked for exhaustiveness (docs/adr/0016-union-cases-are-opt-in.md).
    // None is a real case and default(Option<T>) is it, so forgetting it is reported
    // rather than compiled silently. The protocol is implemented explicitly on IUnionMembers, because its
    // HasValue means "holds a case" while this type's own HasValue means "is Some".

    /// <summary>
    /// The union protocol the C# compiler reads to treat an option as a union of <see cref="Some{T}"/> and
    /// <see cref="Cases.None"/>. It is compiler plumbing: match on the case types instead of calling it.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// string shown = option switch { Some&lt;User&gt; some =&gt; some.Value.Name, None =&gt; "nobody" };
    /// </code>
    /// </example>
    [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "The C# compiler reads the union protocol only from a nested interface named IUnionMembers; it cannot move.")]
    public interface IUnionMembers
    {
        /// <summary>The active case, boxed. Never <see langword="null"/>: an absent option is the <see cref="Cases.None"/> case.</summary>
        /// <remarks>Boxes the case on every read. A case-type <see langword="switch"/> never reads it.</remarks>
        /// <example>
        /// <code language="csharp">
        /// object? active = ((Option&lt;int&gt;.IUnionMembers)option).Value;
        /// </code>
        /// </example>
        object? Value { get; }

        /// <summary>Whether the option holds a case, which it always does: an absent option is <see cref="Cases.None"/>.</summary>
        /// <example>
        /// <code language="csharp">
        /// bool holdsCase = ((Option&lt;int&gt;.IUnionMembers)option).HasValue;
        /// </code>
        /// </example>
        bool HasValue { get; }

        /// <summary>Reads the present case.</summary>
        /// <param name="value">The present case when this returns <see langword="true"/>.</param>
        /// <returns><see langword="true"/> when the option holds a value.</returns>
        /// <example>
        /// <code language="csharp">
        /// bool present = ((Option&lt;int&gt;.IUnionMembers)option).TryGetValue(out Some&lt;int&gt; some);
        /// </code>
        /// </example>
        bool TryGetValue(out Some<T> value);

        /// <summary>Reads the absent case.</summary>
        /// <param name="value">The absent case when this returns <see langword="true"/>.</param>
        /// <returns><see langword="true"/> when the option holds no value.</returns>
        /// <example>
        /// <code language="csharp">
        /// bool absent = ((Option&lt;int&gt;.IUnionMembers)option).TryGetValue(out None none);
        /// </code>
        /// </example>
        bool TryGetValue(out None value);

        /// <summary>Builds a present option from its case, as <see cref="Some(T)"/> does.</summary>
        /// <param name="value">The present case.</param>
        /// <returns>A present option.</returns>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;int&gt; option = new Some&lt;int&gt;(42);
        /// </code>
        /// </example>
        static abstract Option<T> Create(Some<T> value);

        /// <summary>Builds an absent option from its case, as <see cref="Option{T}.None"/> does.</summary>
        /// <param name="value">The absent case.</param>
        /// <returns>An absent option.</returns>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;int&gt; option = new None();
        /// </code>
        /// </example>
        static abstract Option<T> Create(None value);
    }

    static Option<T> IUnionMembers.Create(Some<T> value) => Some(value.Value);

    static Option<T> IUnionMembers.Create(None value) => default;

    object? IUnion.Value => ((IUnionMembers)this).Value;

    object? IUnionMembers.Value => HasValue ? new Some<T>(_value!) : new None();

    bool IUnionMembers.HasValue => true;

    bool IUnionMembers.TryGetValue(out Some<T> value)
    {
        value = new Some<T>(_value!);
        return HasValue;
    }

    bool IUnionMembers.TryGetValue(out None value)
    {
        value = default;
        return !HasValue;
    }
}
