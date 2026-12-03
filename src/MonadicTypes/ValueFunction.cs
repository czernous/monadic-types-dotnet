using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>
/// Carries the complete input, output, and implementation types of an
/// allocation-free callable so generic consumers can infer every type.
/// </summary>
/// <typeparam name="TIn">Input value type.</typeparam>
/// <typeparam name="TOut">Output value type.</typeparam>
/// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
/// <param name="function">Callable value to wrap.</param>
/// <example>
/// <code language="csharp">
/// ValueFunction&lt;User, int, GetId&gt; function = new(default);
/// </code>
/// </example>
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types", Justification = "A callable wrapper is invoked, never compared; equality members would add public API with no use (do not erode the developer surface).")]
public readonly struct ValueFunction<TIn, TOut, TFunction>(TFunction function) : IValueFunction<TIn, TOut>
    where TFunction : struct, IValueFunction<TIn, TOut>
{
    private readonly TFunction _function = function;

    /// <summary>Forwards <paramref name="value"/> to the wrapped value function.</summary>
    /// <param name="value">Input value.</param>
    /// <returns>The transformed output.</returns>
    /// <example>
    /// <code language="csharp">
    /// int id = Operations.Functions.GetId.Invoke(user);
    /// </code>
    /// </example>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TOut Invoke(TIn value) => _function.Invoke(value);
}
