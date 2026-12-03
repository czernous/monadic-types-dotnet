using System.IO.Compression;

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

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string[] Without(string[] entries, string excluded) =>
        [.. entries.Where(entry => !string.Equals(entry, excluded, StringComparison.Ordinal))];

    private string Package(string[] entries)
    {
        string path = Path.Combine(_root, $"{Guid.NewGuid():N}.nupkg");
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (string entry in entries)
        {
            _ = archive.CreateEntry(entry);
        }

        return path;
    }
}
