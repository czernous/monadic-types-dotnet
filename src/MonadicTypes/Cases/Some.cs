namespace MonadicTypes.Cases;

/// <summary>
/// The present case of <see cref="Option{T}"/>, for matching an option as a union. A value type, so building and
/// matching one allocates nothing.
/// </summary>
/// <example>
/// <code language="csharp">
/// string shown = option switch { Some&lt;User&gt; some =&gt; some.Value.Name, None =&gt; "nobody" };
/// </code>
/// </example>
/// <typeparam name="T">Contained value type.</typeparam>
/// <param name="Value">The contained value.</param>
public readonly record struct Some<T>(T Value)
{
    /// <summary>The contained value.</summary>
    /// <example>
    /// <code language="csharp">
    /// string name = option is Some&lt;User&gt; some ? some.Value.Name : "nobody";
    /// </code>
    /// </example>
    public T Value { get; init; } = Value;
}
