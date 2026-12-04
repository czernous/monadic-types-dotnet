namespace MonadicTypes.Cases;

/// <summary>
/// The success case of <see cref="Result{T, E}"/>, for matching a result as a union. A value type, so building and
/// matching one allocates nothing.
/// </summary>
/// <example>
/// <code language="csharp">
/// string shown = result switch { Ok&lt;Order&gt; ok =&gt; ok.Value.Number, Fail&lt;Error&gt; fail =&gt; fail.Error.Code };
/// </code>
/// </example>
/// <typeparam name="T">Success value type.</typeparam>
/// <param name="Value">The success value.</param>
public readonly record struct Ok<T>(T Value)
{
    /// <summary>The success value.</summary>
    /// <example>
    /// <code language="csharp">
    /// int id = result is Ok&lt;int&gt; ok ? ok.Value : 0;
    /// </code>
    /// </example>
    public T Value { get; init; } = Value;
}
