using System.IO.Compression;
using System.Text;

namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// mt-pack's inspection of each built package, run against synthetic archives so every way a package can be
/// wrong is shown to fail and a complete package is shown to pass.
/// </summary>
public sealed class PackageVerificationTests : IDisposable
{
    private static readonly string[] Common = ["README.md", "LICENSE", "NOTICE"];
    private static readonly string[] RuntimeAssets =
        [.. Common, "lib/net10.0/MonadicTypes.dll", "lib/net11.0/MonadicTypes.dll"];
    private static readonly string[] AnalyzerAssets =
    [
        .. Common,
        "analyzers/dotnet/roslyn5.0/cs/MonadicTypes.Analyzers.dll",
        "analyzers/dotnet/roslyn5.0/cs/MonadicTypes.Analyzers.pdb",
        "analyzers/dotnet/roslyn5.12/cs/MonadicTypes.Analyzers.dll",
        "analyzers/dotnet/roslyn5.12/cs/MonadicTypes.Analyzers.pdb",
    ];

    private readonly string _root = Directory.CreateTempSubdirectory("mt-pack-verify-").FullName;

    [Fact]
    public void ACompleteRuntimePackagePasses() =>
        Assert.Equal(0, Pack.VerifyPackage(Package(RuntimeAssets), "MonadicTypes.NET"));

    [Theory]
    [InlineData("README.md")]
    [InlineData("LICENSE")]
    [InlineData("NOTICE")]
    [InlineData("lib/net10.0/MonadicTypes.dll")]
    [InlineData("lib/net11.0/MonadicTypes.dll")]
    public void ARuntimePackageMissingAnAssetFails(string missing) =>
        Assert.NotEqual(0, Pack.VerifyPackage(Package(Without(RuntimeAssets, missing)), "MonadicTypes.NET"));

    [Fact]
    public void ACompleteAnalyzerPackagePasses() =>
        Assert.Equal(0, Pack.VerifyPackage(Package(AnalyzerAssets), "MonadicTypes.NET.Analyzers"));

    [Theory]
    [InlineData("analyzers/dotnet/roslyn5.0/cs/MonadicTypes.Analyzers.dll")]
    [InlineData("analyzers/dotnet/roslyn5.12/cs/MonadicTypes.Analyzers.dll")]
    [InlineData("analyzers/dotnet/roslyn5.0/cs/MonadicTypes.Analyzers.pdb")]
    public void AnAnalyzerPackageMissingARoslynBuildFails(string missing) =>
        Assert.NotEqual(
            0,
            Pack.VerifyPackage(Package(Without(AnalyzerAssets, missing)), "MonadicTypes.NET.Analyzers"));

    [Theory]
    [InlineData("analyzers/dotnet/cs/MonadicTypes.Analyzers.dll")]
    [InlineData("lib/netstandard2.0/MonadicTypes.Analyzers.dll")]
    public void AnAnalyzerPackageWithAStrayAssetFails(string stray) =>
        Assert.NotEqual(
            0,
            Pack.VerifyPackage(Package([.. AnalyzerAssets, stray]), "MonadicTypes.NET.Analyzers"));

    [Theory]
    [InlineData("MonadicTypes.NET.Async", "MonadicTypes.NET")]
    [InlineData("MonadicTypes.NET.Diagnostics", "MonadicTypes.NET.Errors")]
    [InlineData("MonadicTypes.NET.AspNetCore.OpenApi", "MonadicTypes.NET.AspNetCore", "Microsoft.AspNetCore.OpenApi", "Microsoft.OpenApi")]
    public void AllowedDependenciesPass(string packageId, params string[] dependencies) =>
        Assert.Null(Pack.FindUnlistedDependency(Nuspec(dependencies), packageId));

    [Theory]
    [InlineData("MonadicTypes.NET", "MonadicTypes.NET.Errors")]
    [InlineData("MonadicTypes.NET.Async", "MonadicTypes.NET.Errors")]
    [InlineData("MonadicTypes.NET.Errors", "Microsoft.Extensions.Logging")]
    [InlineData("MonadicTypes.NET.AspNetCore", "MonadicTypes.NET.Async")]
    [InlineData("MonadicTypes.NET.Analyzers", "MonadicTypes.NET")]
    [InlineData("MonadicTypes.NET.Generators", "Microsoft.CodeAnalysis.CSharp")]
    public void RejectsAnUnlistedDependency(string packageId, string dependency) =>
        Assert.Equal(dependency, Pack.FindUnlistedDependency(Nuspec([dependency]), packageId));

    [Fact]
    public void ARuntimePackageWithAnUnlistedDependencyFails() =>
        Assert.NotEqual(
            0,
            Pack.VerifyPackage(Package(RuntimeAssets, "MonadicTypes.NET", ["MonadicTypes.NET.Errors"]), "MonadicTypes.NET"));

    [Fact]
    public void APackageWithoutANuspecFails() =>
        Assert.NotEqual(0, Pack.VerifyPackage(Package(RuntimeAssets, nuspecId: null, []), "MonadicTypes.NET"));

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>
    /// Two groups, as pack writes one per target framework, so a dependency in the second group is read too.
    /// </summary>
    /// <param name="dependencies">The dependency ids written into the second group.</param>
    /// <returns>The nuspec's UTF-8 bytes.</returns>
    private static byte[] Nuspec(string[] dependencies)
    {
        string group = string.Concat(dependencies.Select(static id => $"<dependency id=\"{id}\" version=\"1.0.0\" exclude=\"Build,Analyzers\" />"));
        return Encoding.UTF8.GetBytes(
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><package><metadata><id>Fixture</id><dependencies>" +
            $"<group targetFramework=\"net10.0\" /><group targetFramework=\"net11.0\">{group}</group>" +
            "</dependencies><frameworkReferences><group targetFramework=\"net10.0\">" +
            "<frameworkReference name=\"Microsoft.AspNetCore.App\" /></group></frameworkReferences></metadata></package>");
    }

    private static string[] Without(string[] entries, string excluded) =>
        [.. entries.Where(entry => !string.Equals(entry, excluded, StringComparison.Ordinal))];

    private string Package(string[] entries) => Package(entries, InferPackageId(entries), []);

    private string Package(string[] entries, string? nuspecId, string[] dependencies)
    {
        string path = Path.Combine(_root, $"{Guid.NewGuid():N}.nupkg");
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (string entry in entries)
        {
            _ = archive.CreateEntry(entry);
        }

        if (nuspecId is not null)
        {
            using Stream nuspec = archive.CreateEntry($"{nuspecId}.nuspec").Open();
            nuspec.Write(Nuspec(dependencies));
        }

        return path;
    }

    private static string InferPackageId(string[] entries) =>
        entries.Any(static entry => entry.Contains("MonadicTypes.Analyzers", StringComparison.Ordinal))
            ? "MonadicTypes.NET.Analyzers"
            : "MonadicTypes.NET";
}
