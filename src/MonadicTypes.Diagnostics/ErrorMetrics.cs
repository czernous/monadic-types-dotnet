using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Metrics;
using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>
/// Vendor-neutral error counter backed by a caller-owned Meter. Export through
/// OpenTelemetry, Prometheus, or any System.Diagnostics.Metrics listener.
/// </summary>
/// <example>
/// <code language="csharp">
/// ErrorMetrics metrics = new(new Meter("Orders.Api"));
/// Result&lt;Order, Error&gt; observed = order.TapError(metrics, static (Error error, ErrorMetrics recorder) =&gt; recorder.Record(error));
/// </code>
/// </example>
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types", Justification = "A recorder handle is used, never compared; equality members would add public API with no use (do not erode the developer surface).")]
public readonly struct ErrorMetrics
{
    private readonly Counter<long> _counter;
    private readonly bool _includeErrorCode;

    /// <summary>Gets a recorder that performs no work and creates no instrument.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorMetrics metrics = ErrorMetrics.Disabled;
    /// </code>
    /// </example>
    public static ErrorMetrics Disabled => default;

    /// <summary>Gets whether the counter currently has an enabled listener.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (metrics.IsEnabled) metrics.Record(error);
    /// </code>
    /// </example>
    public bool IsEnabled => _counter?.Enabled is true;

    /// <summary>Creates an error counter on a caller-owned meter.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorMetrics metrics = new(meter, includeErrorCode: false);
    /// </code>
    /// </example>
    /// <param name="meter">The meter through which consumers export measurements.</param>
    /// <param name="includeErrorCode">Whether to add the potentially high-cardinality error code tag.</param>
    /// <param name="instrumentName">The counter instrument name.</param>
    public ErrorMetrics(
        Meter meter,
        bool includeErrorCode = false,
        string instrumentName = "monadic.errors")
    {
        ArgumentNullException.ThrowIfNull(meter);
        ArgumentException.ThrowIfNullOrWhiteSpace(instrumentName);
        _counter = meter.CreateCounter<long>(
            instrumentName,
            description: "Number of observed Result errors.");
        _includeErrorCode = includeErrorCode;
    }

    /// <summary>Records one observed error when the counter has an enabled listener.</summary>
    /// <example>
    /// <code language="csharp">
    /// metrics.Record(error);
    /// </code>
    /// </example>
    /// <param name="error">The initialized error to categorize and count.</param>
    /// <exception cref="ArgumentNullException">The counter is enabled and <paramref name="error"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SuppressMessage("Roslynator", "RCS1256:Invalid argument null check", Justification = "The parameter is nullable by contract: a disabled or unsampled recorder accepts null at no cost, and null is refused only once work is required, as the documented ArgumentNullException states. A non-nullable annotation would change the public signature.")]
    public void Record(Error? error)
    {
        Counter<long>? counter = _counter;
        if (counter?.Enabled != true)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(error);

        string category = ErrorTelemetry.GetCategoryName(error.Type);
        if (_includeErrorCode)
        {
            counter.Add(
                1,
                new KeyValuePair<string, object?>("error.category", category),
                new KeyValuePair<string, object?>("error.type", error.Code));
            return;
        }

        counter.Add(1, new KeyValuePair<string, object?>("error.category", category));
    }
}
