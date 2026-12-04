namespace MonadicTypes;

/// <summary>
/// Represents the single possible value of a successful operation that does
/// not return data. It is the C# equivalent of Rust's unit value, <c language="csharp">()</c>.
/// </summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Unit, Error&gt; saved = Result&lt;Unit, Error&gt;.Ok(Unit.Value);
/// </code>
/// </example>
public readonly record struct Unit
{
    /// <summary>Gets the sole unit value.</summary>
    /// <example>
    /// <code language="csharp">
    /// Unit completed = Unit.Value;
    /// </code>
    /// </example>
    public static Unit Value => default;

    /// <summary>Returns the canonical unit representation.</summary>
    /// <returns>The text "()".</returns>
    /// <example>
    /// <code language="csharp">
    /// string text = Unit.Value.ToString();
    /// </code>
    /// </example>
    public override string ToString() => "()";
}
