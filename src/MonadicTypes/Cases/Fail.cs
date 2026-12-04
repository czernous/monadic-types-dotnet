namespace MonadicTypes.Cases;

/// <summary>
/// The failure case of <see cref="Result{T, E}"/>, for matching a result as a union. A value type, so building and
/// matching one allocates nothing.
/// </summary>
/// <example>
/// <code language="csharp">
/// string shown = result switch { Ok&lt;Order&gt; ok =&gt; ok.Value.Number, Fail&lt;Error&gt; fail =&gt; fail.Error.Code };
/// </code>
/// </example>
/// <typeparam name="TError">Error value type.</typeparam>
/// <param name="Error">The error.</param>
public readonly record struct Fail<TError>(TError Error) where TError : notnull
{
    /// <summary>The error.</summary>
    /// <example>
    /// <code language="csharp">
    /// string code = result is Fail&lt;Error&gt; fail ? fail.Error.Code : "";
    /// </code>
    /// </example>
    public TError Error { get; init; } = Error;
}
