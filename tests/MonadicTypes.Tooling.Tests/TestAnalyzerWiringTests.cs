using System.Diagnostics;
using System.Text.Json;

namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// The repository's test-code rules only protect the suites that load them, and a rule that stops loading
/// fails nothing. So the wiring itself is asserted: MSBuild evaluates each suite and must report a reference
/// to the analyzer project that is consumed as an analyzer, not as a library.
/// </summary>
public sealed class TestAnalyzerWiringTests
{
    private const string AnalyzerProject = "MonadicTypes.TestAnalyzers.csproj";

    [Fact]
    public async Task EveryTestSuiteLoadsTheTestAnalyzer()
    {
        string root = FindRepositoryRoot();
        string[] suites = [.. Directory.GetFiles(Path.Combine(root, "tests"), "*.csproj", SearchOption.AllDirectories)
            .Where(static path => Path.GetFileNameWithoutExtension(path).EndsWith("Tests", StringComparison.Ordinal)
                && !string.Equals(
                Path.GetFileNameWithoutExtension(path), "MonadicTypes.TestAnalyzers.Tests", StringComparison.Ordinal))];

        // A scan that found nothing would pass vacuously.
        Assert.True(suites.Length >= 15, $"Expected at least 15 test suites, found {suites.Length}.");

        bool[] wired = await Task.WhenAll(suites.Select(static suite => LoadsAnalyzerAsync(suite)));
        string[] missing = [.. suites.Zip(wired)
            .Where(static pair => !pair.Second)
            .Select(static pair => Path.GetFileNameWithoutExtension(pair.First))];

        Assert.True(missing.Length is 0, $"Suites not loading {AnalyzerProject} as an analyzer: {string.Join(", ", missing)}");
    }

    [Fact]
    public async Task ASmokeApplicationDoesNotLoadTheTestAnalyzer()
    {
        string smoke = Path.Combine(FindRepositoryRoot(), "tests", "MonadicTypes.AotSmoke", "MonadicTypes.AotSmoke.csproj");

        Assert.False(await LoadsAnalyzerAsync(smoke));
    }

    private static async Task<bool> LoadsAnalyzerAsync(string project)
    {
        using JsonDocument items = JsonDocument.Parse(await ProjectReferencesAsync(project));
        if (!items.RootElement.GetProperty("Items").TryGetProperty("ProjectReference", out JsonElement references))
        {
            return false;
        }

        using JsonElement.ArrayEnumerator entries = references.EnumerateArray();
        return entries.Any(static reference =>
                reference.GetProperty("Identity").GetString()!.EndsWith(AnalyzerProject, StringComparison.OrdinalIgnoreCase)
                && HasMetadata(reference, "OutputItemType", "Analyzer")
                && HasMetadata(reference, "ReferenceOutputAssembly", "false"));
    }

    private static bool HasMetadata(JsonElement item, string name, string value) =>
        item.TryGetProperty(name, out JsonElement metadata)
        && string.Equals(metadata.GetString(), value, StringComparison.OrdinalIgnoreCase);

    private static async Task<string> ProjectReferencesAsync(string project)
    {
        ProcessStartInfo start = new("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string argument in (string[])["msbuild", project, "-getItem:ProjectReference", "-nologo"])
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)
            ?? throw new InvalidOperationException($"dotnet msbuild did not start for {project}.");
        Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        string output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode is 0, $"dotnet msbuild failed for {project}: {await error}");
        return output;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null
               && !File.Exists(Path.Combine(directory.FullName, "src", "Directory.Build.props")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
