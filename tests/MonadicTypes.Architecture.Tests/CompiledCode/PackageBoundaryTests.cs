using System.Collections.Immutable;

namespace MonadicTypes.Architecture.Tests.CompiledCode;

/// <summary>
/// Each runtime package compiles against only the framework and sibling assemblies its boundary allows, read
/// from the compiled reference table rather than the project file.
/// </summary>
public sealed class PackageBoundaryTests
{
    [Fact]
    public void EveryRuntimeAssemblyHasABoundary()
    {
        string[] scanned = [.. ShippingAssemblyTests.RuntimeAssemblies()
            .Select(static row => Path.GetFileNameWithoutExtension(row.Data))
            .Order(StringComparer.Ordinal)];

        Assert.Equal(10, scanned.Length);
        Assert.Equal(scanned, PackageBoundaries.Allowed.Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ShippingAssemblyTests.RuntimeAssemblies), MemberType = typeof(ShippingAssemblyTests))]
    public void EveryShippingAssemblyReferencesOnlyItsAllowedSet(string assemblyPath)
    {
        string assembly = Path.GetFileNameWithoutExtension(assemblyPath);
        Assert.True(PackageBoundaries.Allowed.TryGetValue(assembly, out ImmutableArray<string> allowed), assembly);
        Assert.NotEmpty(PackageBoundaries.ReadReferences(assemblyPath));

        ImmutableArray<string> disallowed = PackageBoundaries.FindDisallowedReferences(assemblyPath, allowed);
        Assert.True(
            disallowed.IsEmpty,
            assembly + " references assemblies outside its package boundary (AGENTS.md, Package boundaries):" +
            Environment.NewLine + string.Join(Environment.NewLine, disallowed));
    }

    /// <summary>
    /// This test assembly references xunit, which no runtime package may: checked against the core package's
    /// boundary it must be reported, and the sibling runtime packages it references must be too.
    /// </summary>
    [Fact]
    public void ReportsAPlantedReference()
    {
        ImmutableArray<string> disallowed = PackageBoundaries.FindDisallowedReferences(
            typeof(PackageBoundaryTests).Assembly.Location,
            PackageBoundaries.Allowed["MonadicTypes"]);

        Assert.Contains("xunit.v3.core", disallowed, StringComparer.Ordinal);
        Assert.Contains("MonadicTypes.Errors", disallowed, StringComparer.Ordinal);
        Assert.DoesNotContain("System.Runtime", disallowed, StringComparer.Ordinal);
    }
}
