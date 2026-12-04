using System.Text.Json;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Reads the public operations of the runtime packages from <c language="text">docs/api-manifest.json</c>, the generated list of
/// every public member the documentation tool publishes.
/// </summary>
/// <remarks>
/// The manifest is the one inventory of the public surface that already fails the build when it drifts
/// (<c language="text">mt-docs verify</c>), so deriving the budget coverage from it means a new public member cannot ship
/// without a budget row. Types have no row (a type is not an operation), and the analyzer and generator
/// packages have none (they run inside the compiler, not on a caller's path).
/// </remarks>
internal static class ApiManifest
{
    private static readonly string[] CompilerPackages =
    [
        "MonadicTypes.Analyzers",
        "MonadicTypes.AspNetCore.OpenApi.Analyzers",
        "MonadicTypes.Generators",
    ];

    public static IReadOnlyList<string> OperationIds(string manifestPath)
    {
        using FileStream stream = File.OpenRead(manifestPath);
        using JsonDocument document = JsonDocument.Parse(stream);
        List<string> ids = [];
        using JsonElement.ArrayEnumerator packages = document.RootElement.GetProperty("packages").EnumerateArray();
        foreach (JsonElement package in packages)
        {
            if (CompilerPackages.Contains(package.GetProperty("project").GetString()!, StringComparer.Ordinal))
            {
                continue;
            }

            using JsonElement.ArrayEnumerator members = package.GetProperty("members").EnumerateArray();
            foreach (JsonElement member in members)
            {
                if (string.Equals(member.GetProperty("kind").GetString(), "member", StringComparison.Ordinal)
                    && OnThisFramework(member))
                {
                    ids.Add(member.GetProperty("id").GetString()!);
                }
            }
        }

        return ids;
    }

    /// <summary>
    /// Whether a manifest member exists on the framework these tests run on. A member that exists on one framework only
    /// (the .NET 11 union surface) is budgeted and probed on that framework, since on the others there is nothing to call.
    /// </summary>
    /// <param name="member">The manifest entry.</param>
    /// <returns><see langword="true"/> unless the entry names another framework.</returns>
    private static bool OnThisFramework(JsonElement member) =>
        !member.TryGetProperty("onlyOn", out JsonElement onlyOn)
        || string.Equals(onlyOn.GetString(), CurrentFramework, StringComparison.Ordinal);

#if NET11_0_OR_GREATER
    private const string CurrentFramework = "net11.0";
#else
    private const string CurrentFramework = "net10.0";
#endif

    public static string DefaultPath { get; } = Path.Combine(RepositoryRoot(), "docs", "api-manifest.json");

    private static string RepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MonadicTypes.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"No MonadicTypes.slnx above {AppContext.BaseDirectory}.");
    }
}
