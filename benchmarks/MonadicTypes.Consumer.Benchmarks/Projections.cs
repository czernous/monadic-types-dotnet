using MonadicTypes;

namespace Benchmarks;

/// <summary>Real generated-callable inputs for consumer syntax measurements.</summary>
internal static partial class Projections
{
    /// <summary>Transforms one value with the same semantics as the bare control.</summary>
    /// <param name="value">Value to transform.</param>
    /// <returns>A successful result holding the widened, incremented value.</returns>
    [GenerateValueFunction]
    public static Result<long, int> Widen(int value) => Result<long, int>.Ok(value + 1L);
}
