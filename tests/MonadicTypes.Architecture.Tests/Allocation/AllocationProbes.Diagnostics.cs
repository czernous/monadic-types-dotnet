using System.Diagnostics;
using System.Diagnostics.Metrics;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    private static readonly AllocationProbe[] DiagnosticsProbes =
    [
        new("F:MonadicTypes.ErrorActivityStatusPolicy.Automatic", static () => PerCall(0, static _ => ErrorActivityStatusPolicy.Automatic)),
        new("F:MonadicTypes.ErrorActivityStatusPolicy.MarkError", static () => PerCall(0, static _ => ErrorActivityStatusPolicy.MarkError)),
        new("F:MonadicTypes.ErrorActivityStatusPolicy.Preserve", static () => PerCall(0, static _ => ErrorActivityStatusPolicy.Preserve)),
        new("F:MonadicTypes.ErrorTelemetryMessagePolicy.Include", static () => PerCall(0, static _ => ErrorTelemetryMessagePolicy.Include)),
        new("F:MonadicTypes.ErrorTelemetryMessagePolicy.Omit", static () => PerCall(0, static _ => ErrorTelemetryMessagePolicy.Omit)),
        new("F:MonadicTypes.ErrorTelemetryMessagePolicy.PublicOnly", static () => PerCall(0, static _ => ErrorTelemetryMessagePolicy.PublicOnly)),

        // Creating the counter is registration: a fresh Meter per sample, since a Meter hands back the
        // instrument it already created for the same name.
        new("M:MonadicTypes.ErrorMetrics.#ctor(System.Diagnostics.Metrics.Meter,System.Boolean,System.String)",
            static () => Cold(static () => new Meter("MonadicTypes.Architecture.Tests.Budget"), static meter => new ErrorMetrics(meter, includeErrorCode: false, "monadic.errors"))),
        new("P:MonadicTypes.ErrorMetrics.Disabled",
            static () => PerCall(0, static _ => ErrorMetrics.Disabled)),
        new("P:MonadicTypes.ErrorMetrics.IsEnabled",
            static () => PerCall(Telemetry.Metrics, static metrics => metrics.IsEnabled)),

        // Recording with a listener attached, the path that does work; a disabled counter returns before it.
        new("M:MonadicTypes.ErrorMetrics.Record(MonadicTypes.Error)",
            static () => PerCall(Telemetry.Metrics, static metrics =>
            {
                metrics.Record(F.Err);
                return metrics;
            })),

        // An Activity keeps every event added to it, so recording on one activity repeatedly charges each call
        // with the event the activity stores.
        new("M:MonadicTypes.ErrorTelemetry.Record(System.Diagnostics.Activity,MonadicTypes.Error,MonadicTypes.ErrorActivityStatusPolicy)",
            static () => PerCall(Telemetry.Activity, static activity =>
            {
                ErrorTelemetry.Record(activity, F.Err, ErrorActivityStatusPolicy.Automatic);
                return activity;
            })),
        new("M:MonadicTypes.ErrorTelemetry.Record(System.Diagnostics.Activity,MonadicTypes.Error,MonadicTypes.ErrorActivityStatusPolicy,MonadicTypes.ErrorTelemetryMessagePolicy)",
            static () => PerCall(Telemetry.Activity, static activity =>
            {
                ErrorTelemetry.Record(activity, F.Err, ErrorActivityStatusPolicy.Automatic, ErrorTelemetryMessagePolicy.PublicOnly);
                return activity;
            })),
    ];

    /// <summary>An enabled counter and a recording activity, built once outside every measurement.</summary>
    private static class Telemetry
    {
        private static readonly Meter Meter = new("MonadicTypes.Architecture.Tests.Recording");
        private static readonly MeterListener Listener = StartListener();

        public static readonly ErrorMetrics Metrics = CreateMetrics();
        public static readonly Activity Activity = new("MonadicTypes.Architecture.Tests.Recording");

        private static MeterListener StartListener()
        {
            MeterListener listener = new()
            {
                InstrumentPublished = static (instrument, listener) =>
                {
                    if (string.Equals(instrument.Meter.Name, "MonadicTypes.Architecture.Tests.Recording", StringComparison.Ordinal))
                    {
                        listener.EnableMeasurementEvents(instrument);
                    }
                },
            };
            listener.SetMeasurementEventCallback<long>(static (_, _, _, _) => { });
            listener.Start();
            return listener;
        }

        private static ErrorMetrics CreateMetrics()
        {
            _ = Listener;
            ErrorMetrics metrics = new(Meter);

            // Without a listener the counter is disabled and Record returns before doing anything, which would
            // measure the wrong path at 0 B.
            return metrics.IsEnabled
                ? metrics
                : throw new InvalidOperationException("The measurement listener did not enable the error counter.");
        }
    }
}
