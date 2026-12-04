using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Testing;

/// <summary>Exception thrown by framework-neutral MonadicTypes.NET test assertions.</summary>
/// <param name="message">Assertion failure message.</param>
/// <example>
/// <code language="csharp">
/// MonadicAssertionException failure = Assert.Throws&lt;MonadicAssertionException&gt;(() =&gt; missing.ValueOrFail());
/// </code>
/// </example>
[SuppressMessage("Design", "CA1032:Implement standard exception constructors", Justification = "Assertions construct this exception only with a message; parameterless and inner-exception constructors would add public API with no caller (do not erode the developer surface).")]
public sealed class MonadicAssertionException(string message) : Exception(message);
