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
    private const int ColdWarmups = 3;
    private const int ColdSamples = 5;
    private const int RepeatedSamples = 3;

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

    /// <summary>
    /// The bytes one call allocates, rounded up, so a single byte in the whole measured run still reads as a
    /// non-zero figure against a 0 B budget.
    /// </summary>
    /// <remarks>
    /// The smallest of several measured runs is reported. A cost paid once on this thread (a lazily created
    /// static, a thread-local buffer another test in the process happened not to create first) lands in one run
    /// and, rounded up, read as one byte over budget; a cost the operation pays on every call appears in every
    /// run, so the minimum still catches it.
    /// </remarks>
    /// <typeparam name="TState">The input the operation reads.</typeparam>
    /// <typeparam name="TResult">The operation's result.</typeparam>
    /// <param name="state">The input, built once outside the measured window.</param>
    /// <param name="operation">The call being measured.</param>
    /// <returns>The bytes allocated per call, rounded up.</returns>
    public static long PerCall<TState, TResult>(TState state, Func<TState, TResult> operation)
    {
        long smallest = long.MaxValue;
        for (int sample = 0; sample < RepeatedSamples; sample++)
        {
            smallest = Math.Min(smallest, (Measure(state, operation) + MeasuredIterations - 1) / MeasuredIterations);
        }

        return smallest;
    }

    /// <summary>
    /// The bytes one call allocates on a fresh fixture, for cold members (registration, catalog construction,
    /// document generation) whose fixture changes with every call and so cannot be measured by repetition.
    /// </summary>
    /// <remarks>
    /// The fixture is built outside the measured window. The smallest of several samples is reported, so a
    /// one-time cost (a lazily created static, a first JIT of a generic instantiation) left over from the
    /// warm-up is not charged to the operation.
    /// </remarks>
    /// <typeparam name="TState">The fixture the operation consumes.</typeparam>
    /// <typeparam name="TResult">The operation's result.</typeparam>
    /// <param name="fixture">Builds a fresh fixture for each sample.</param>
    /// <param name="operation">The call being measured.</param>
    /// <returns>The smallest per-sample figure.</returns>
    public static long Cold<TState, TResult>(Func<TState> fixture, Func<TState, TResult> operation)
    {
        for (int iteration = 0; iteration < ColdWarmups; iteration++)
        {
            Sink<TResult>.Value = operation(fixture());
        }

        long smallest = long.MaxValue;
        for (int sample = 0; sample < ColdSamples; sample++)
        {
            TState state = fixture();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Sink<TResult>.Value = operation(state);
            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        return smallest;
    }

    private static class Sink<T>
    {
        [SuppressMessage("Major Code Smell", "S4487:Unread private fields should be removed", Justification = "A write-only sink: storing the result keeps the JIT from eliminating the allocation being measured.")]
        public static T? Value;
    }
}
