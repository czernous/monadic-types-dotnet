namespace MonadicTypes.Collections;

/// <summary>
/// Adapts a selector that takes caller state to the value-function core, carrying the state in the struct so the
/// caller's lambda stays static.
/// </summary>
/// <typeparam name="TSource">Source item type.</typeparam>
/// <typeparam name="TState">Caller state type.</typeparam>
/// <typeparam name="TOut">Selector result type.</typeparam>
/// <param name="state">State passed unchanged to every call.</param>
/// <param name="selector">The caller's selector, already checked for null.</param>
internal readonly struct StateSelector<TSource, TState, TOut>(TState state, Func<TSource, TState, TOut> selector)
    : IValueFunction<TSource, TOut>
{
    /// <inheritdoc />
    public TOut Invoke(TSource value) => selector(value, state);
}
