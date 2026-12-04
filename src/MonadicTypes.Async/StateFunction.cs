namespace MonadicTypes.Async;

/// <summary>
/// Carries a caller's state beside a callback that takes it, as a value function, so a caller-state overload can
/// reuse the allocation-free callable path instead of capturing the state in a closure.
/// </summary>
/// <typeparam name="TIn">The callback's input.</typeparam>
/// <typeparam name="TState">The caller's state.</typeparam>
/// <typeparam name="TOut">The callback's output.</typeparam>
/// <param name="state">The state passed to every invocation.</param>
/// <param name="function">The callback.</param>
internal readonly struct StateFunction<TIn, TState, TOut>(TState state, Func<TIn, TState, TOut> function)
    : IValueFunction<TIn, TOut>
{
    /// <summary>Invokes the callback with <paramref name="value"/> and the carried state.</summary>
    /// <param name="value">The input.</param>
    /// <returns>The callback's output.</returns>
    public TOut Invoke(TIn value) => function(value, state);
}
