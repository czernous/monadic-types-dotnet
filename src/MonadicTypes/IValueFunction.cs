namespace MonadicTypes;

/// <summary>
/// Defines an allocation-free callable value that can be constrained and
/// inlined by the runtime. Implementations should normally be readonly structs.
/// </summary>
/// <typeparam name="TIn">Input value type.</typeparam>
/// <typeparam name="TOut">Output value type.</typeparam>
/// <example>
/// <code language="csharp">
/// Result&lt;int, Error&gt; id = user.Map(new ValueFunction&lt;User, int, GetId&gt;(default));
/// </code>
/// </example>
public interface IValueFunction<in TIn, out TOut>
{
    /// <summary>Transforms <paramref name="value"/> into an output value.</summary>
    /// <param name="value">Input value.</param>
    /// <returns>The transformed output.</returns>
    /// <example>
    /// <code language="csharp">
    /// public readonly struct GetId : IValueFunction&lt;User, int&gt;
    /// {
    ///     public int Invoke(User value) =&gt; value.Id;
    /// }
    /// </code>
    /// </example>
    TOut Invoke(TIn value);
}
