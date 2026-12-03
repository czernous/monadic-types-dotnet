using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Carries an action's input type so generated call sites remain inferable.</summary>
/// <typeparam name="T">Input value type.</typeparam>
/// <typeparam name="TAction">Callable action type.</typeparam>
/// <param name="action">Callable action value to wrap.</param>
/// <example>
/// <code language="csharp">
/// ValueAction&lt;Error, Observe&gt; action = new(default);
/// </code>
/// </example>
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types", Justification = "A callable wrapper is invoked, never compared; equality members would add public API with no use (do not erode the developer surface).")]
public readonly struct ValueAction<T, TAction>(TAction action) : IValueAction<T>
    where TAction : struct, IValueAction<T>
{
    private readonly TAction _action = action;

    /// <summary>Forwards <paramref name="value"/> to the wrapped value action.</summary>
    /// <param name="value">Input value.</param>
    /// <example>
    /// <code language="csharp">
    /// Operations.Functions.Observe.Invoke(error);
    /// </code>
    /// </example>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Invoke(T value) => _action.Invoke(value);
}
