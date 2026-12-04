namespace MonadicTypes.Cases;

/// <summary>
/// The absent case of <see cref="Option{T}"/>, for matching an option as a union. <c language="csharp">default(Option&lt;T&gt;)</c> is
/// this case, so a <see langword="switch"/> that does not handle it is reported by the compiler as not exhaustive.
/// </summary>
/// <example>
/// <code language="csharp">
/// string shown = option switch { Some&lt;User&gt; some =&gt; some.Value.Name, None =&gt; "nobody" };
/// </code>
/// </example>
public readonly record struct None;
