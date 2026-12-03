using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Counts the managed bytes an operation allocates on the calling thread.
/// </summary>
/// <remarks>
/// The accepted 0 B paths were previously checked only by NativeAOT benchmarks someone had to remember to
/// run, so an allocation introduced on a success path reached master with every test green. This turns the
/// contract into a failing test. The operation runs first to populate static lambda caches and let the JIT
/// settle, then repeatedly inside the measured window; results go to a generic static sink so nothing is
/// boxed and nothing is optimized away. It measures the JIT build under test, not NativeAOT, so a pass here
/// does not replace the benchmarks for timing; it does catch any path that allocates on every call.
/// </remarks>
internal static class Allocations
{
    private const int WarmupIterations = 200;
    private const int MeasuredIterations = 10_000;

    public static long Measure<TState, TResult>(TState state, Func<TState, TResult> operation)
    {
        for (int iteration = 0; iteration < WarmupIterations; iteration++)
        {
            Sink<TResult>.Value = operation(state);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int iteration = 0; iteration < MeasuredIterations; iteration++)
        {
            Sink<TResult>.Value = operation(state);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static class Sink<T>
    {
        [SuppressMessage("Major Code Smell", "S4487:Unread private fields should be removed", Justification = "A write-only sink: storing the result keeps the JIT from eliminating the allocation being measured.")]
        public static T? Value;
    }
}
