using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MonadicTypes.Architecture.Tests.CompiledCode;

/// <summary>
/// The package boundaries in <c language="text">AGENTS.md</c>, as the assembly references each runtime package may compile
/// against. A project reference states intent; the compiled assembly's reference table is what a consumer
/// actually loads, so the rule reads that.
/// </summary>
internal static class PackageBoundaries
{
    private const string Framework = "System.*";
    private const string AspNetCore = "Microsoft.AspNetCore.*";
    private const string Extensions = "Microsoft.Extensions.*";
    private const string Core = "MonadicTypes";
    private const string Errors = "MonadicTypes.Errors";

    /// <summary>
    /// Runtime assembly name to the references it may carry. An entry ending in <c language="text">.*</c> admits that name and
    /// every name under it; any other entry admits exactly that assembly. The core depends on nothing; the
    /// small packages on the core; Diagnostics and AspNetCore on Errors; AspNetCore.OpenApi on AspNetCore.
    /// </summary>
    public static readonly ImmutableDictionary<string, ImmutableArray<string>> Allowed =
        ImmutableDictionary.CreateRange<string, ImmutableArray<string>>(
            StringComparer.Ordinal,
            [
                KeyValuePair.Create<string, ImmutableArray<string>>(Core, [Framework]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Async", [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Collections", [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Effects", [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>(Errors, [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Linq", [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Testing", [Framework, Core]),
                KeyValuePair.Create<string, ImmutableArray<string>>("MonadicTypes.Diagnostics", [Framework, Core, Errors]),
                KeyValuePair.Create<string, ImmutableArray<string>>(
                    "MonadicTypes.AspNetCore",
                    [Framework, AspNetCore, Extensions, Core, Errors]),
                KeyValuePair.Create<string, ImmutableArray<string>>(
                    "MonadicTypes.AspNetCore.OpenApi",
                    [Framework, AspNetCore, Extensions, "Microsoft.OpenApi", Core, Errors, "MonadicTypes.AspNetCore"]),
            ]);

    /// <summary>The names in the assembly's reference table.</summary>
    /// <param name="assemblyPath">The compiled assembly to read.</param>
    /// <returns>The referenced assembly names, in ordinal order.</returns>
    public static ImmutableArray<string> ReadReferences(string assemblyPath)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader pe = new(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        return [.. metadata.AssemblyReferences
            .Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The references in <paramref name="assemblyPath"/> that <paramref name="allowed"/> does not admit.</summary>
    /// <param name="assemblyPath">The compiled assembly to read.</param>
    /// <param name="allowed">The boundary entries the references are checked against.</param>
    /// <returns>Every reference no entry admits.</returns>
    public static ImmutableArray<string> FindDisallowedReferences(string assemblyPath, ImmutableArray<string> allowed) =>
        [.. ReadReferences(assemblyPath).Where(reference => !allowed.Any(entry => Admits(entry, reference)))];

    /// <summary>
    /// Whether <paramref name="entry"/> admits <paramref name="reference"/>:
    /// <c language="text">System.*</c> admits System and System.Runtime, never SystemX.
    /// </summary>
    /// <param name="entry">A boundary entry: an exact name, or a stem ending in <c language="text">.*</c>.</param>
    /// <param name="reference">The referenced assembly name.</param>
    /// <returns>Whether the entry admits the reference.</returns>
    private static bool Admits(string entry, string reference)
    {
        if (!entry.EndsWith(".*", StringComparison.Ordinal))
        {
            return string.Equals(entry, reference, StringComparison.Ordinal);
        }

        ReadOnlySpan<char> stem = entry.AsSpan(0, entry.Length - 2);
        return reference.AsSpan().StartsWith(stem, StringComparison.Ordinal)
            && (reference.Length == stem.Length || reference[stem.Length] is '.');
    }
}
