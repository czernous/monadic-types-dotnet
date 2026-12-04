using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using MonadicTypes.Cases;

namespace MonadicTypes;

[Union]
public readonly partial record struct Result<T, E> : IUnion, Result<T, E>.IUnionMembers
{
    // On .NET 11 a result is also a C# union of Ok<T> and Fail<E>, so a switch over
    // the case types is checked for exhaustiveness (docs/adr/0016-union-cases-are-opt-in.md).
    // Every existing member keeps its meaning: the protocol the compiler needs is implemented explicitly on
    // IUnionMembers, so it does not collide with Value or TryGetValue(out T).

    /// <summary>
    /// The union protocol the C# compiler reads to treat a result as a union of <see cref="Ok{T}"/> and
    /// <see cref="Fail{E}"/>. It is compiler plumbing: match on the case types instead of calling it.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// string shown = result switch { Ok&lt;Order&gt; ok =&gt; ok.Value.Number, Fail&lt;Error&gt; fail =&gt; fail.Error.Code };
    /// </code>
    /// </example>
    [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "The C# compiler reads the union protocol only from a nested interface named IUnionMembers; it cannot move.")]
    public interface IUnionMembers
    {
        /// <summary>The active case, boxed, or <see langword="null"/> for an uninitialized result.</summary>
        /// <remarks>Boxes the case on every read. A case-type <see langword="switch"/> never reads it.</remarks>
        /// <example>
        /// <code language="csharp">
        /// object? active = ((Result&lt;int, Error&gt;.IUnionMembers)result).Value;
        /// </code>
        /// </example>
        object? Value { get; }

        /// <summary>Whether the result holds a case: <see langword="false"/> only for an uninitialized result.</summary>
        /// <example>
        /// <code language="csharp">
        /// bool initialized = ((Result&lt;int, Error&gt;.IUnionMembers)result).HasValue;
        /// </code>
        /// </example>
        bool HasValue { get; }

        /// <summary>Reads the success case.</summary>
        /// <param name="value">The success case when this returns <see langword="true"/>.</param>
        /// <returns><see langword="true"/> for a success.</returns>
        /// <example>
        /// <code language="csharp">
        /// bool ok = ((Result&lt;int, Error&gt;.IUnionMembers)result).TryGetValue(out Ok&lt;int&gt; success);
        /// </code>
        /// </example>
        bool TryGetValue(out Ok<T> value);

        /// <summary>Reads the failure case.</summary>
        /// <param name="value">The failure case when this returns <see langword="true"/>.</param>
        /// <returns><see langword="true"/> for a failure.</returns>
        /// <example>
        /// <code language="csharp">
        /// bool failed = ((Result&lt;int, Error&gt;.IUnionMembers)result).TryGetValue(out Fail&lt;Error&gt; failure);
        /// </code>
        /// </example>
        bool TryGetValue(out Fail<E> value);

        /// <summary>Builds a successful result from its case, as <see cref="Ok(T)"/> does.</summary>
        /// <param name="value">The success case.</param>
        /// <returns>A successful result.</returns>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;int, Error&gt; result = new Ok&lt;int&gt;(42);
        /// </code>
        /// </example>
        static abstract Result<T, E> Create(Ok<T> value);

        /// <summary>Builds a failed result from its case, as <see cref="Fail(E)"/> does.</summary>
        /// <param name="value">The failure case.</param>
        /// <returns>A failed result.</returns>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;int, Error&gt; result = new Fail&lt;Error&gt;(error);
        /// </code>
        /// </example>
        static abstract Result<T, E> Create(Fail<E> value);
    }

    static Result<T, E> IUnionMembers.Create(Ok<T> value) => Ok(value.Value);

    static Result<T, E> IUnionMembers.Create(Fail<E> value) => Fail(value.Error);

    object? IUnion.Value => ((IUnionMembers)this).Value;

    object? IUnionMembers.Value => _state switch
    {
        Success => new Ok<T>(_value!),
        Failure => new Fail<E>(_error!),
        _ => null,
    };

    bool IUnionMembers.HasValue => _state != Uninitialized;

    bool IUnionMembers.TryGetValue(out Ok<T> value)
    {
        value = new Ok<T>(_value!);
        return _state == Success;
    }

    bool IUnionMembers.TryGetValue(out Fail<E> value)
    {
        value = new Fail<E>(_error!);
        return _state == Failure;
    }
}
