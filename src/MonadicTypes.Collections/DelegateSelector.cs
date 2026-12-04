namespace MonadicTypes.Collections;

/// <summary>
/// Adapts a selector delegate to the value-function core, so the delegate form of a traversal shares one loop
/// with the struct-callable form instead of repeating it.
/// </summary>
/// <typeparam name="TSource">Source item type.</typeparam>
/// <typeparam name="TOut">Selector result type.</typeparam>
/// <param name="selector">The caller's selector, already checked for null.</param>
internal readonly struct DelegateSelector<TSource, TOut>(Func<TSource, TOut> selector) : IValueFunction<TSource, TOut>
{
    /// <inheritdoc />
    public TOut Invoke(TSource value) => selector(value);
}
