namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>One probe per budgeted operation, keyed by documentation id.</summary>
/// <remarks>
/// Each probe calls the operation the way a consumer would, through <see langword="static"/> lambdas that read their
/// inputs from <see cref="F"/>, so nothing in the measured delegate allocates except the operation. The probes
/// are tables split by package, one partial file each.
/// </remarks>
internal static partial class AllocationProbes
{
    /// <summary>
    /// A nested holder, because static field initializers in different partial files run in no defined order:
    /// building the index from the outer type's initializer could read a table that is still null.
    /// </summary>
    public static IReadOnlyDictionary<string, AllocationProbe> All => Index.Probes;

    private static class Index
    {
        public static readonly Dictionary<string, AllocationProbe> Probes = Build();

        /// <summary>
        /// Dictionary.Add rather than the indexer: a probe written twice for one id fails the type initializer
        /// instead of silently replacing the first.
        /// </summary>
        private static Dictionary<string, AllocationProbe> Build()
        {
            Dictionary<string, AllocationProbe> probes = new(StringComparer.Ordinal);
            AllocationProbe[][] tables =
            [
                CoreProbes, OptionProbes, ResultProbes, CompositionProbes, CombinationProbes, AsyncProbes,
                CollectionsProbes, EffectsProbes, ErrorsProbes, DiagnosticsProbes, LinqProbes, TestingProbes,
                AspNetCoreProbes,
            ];
            foreach (AllocationProbe[] table in tables)
            {
                foreach (AllocationProbe probe in table)
                {
                    probes.Add(probe.Id, probe);
                }
            }

            return probes;
        }
    }
}
