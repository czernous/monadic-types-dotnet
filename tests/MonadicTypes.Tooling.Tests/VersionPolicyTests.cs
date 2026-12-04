using System.Text.RegularExpressions;

namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// Packing compares every package against the last published release, so the baseline must be that release
/// and the version being built must sit above it (docs/adr/0015-a-breaking-change-is-recorded-before-it-merges.md).
/// The newest released heading in CHANGELOG.md is the source of truth, because a CI checkout carries no tags.
/// </summary>
public sealed partial class VersionPolicyTests
{
    [Fact]
    public void BaselineIsTheNewestRelease() =>
        Assert.Equal(NewestRelease(), Property("MonadicTypesBaselineVersion"));

    [Fact]
    public void VersionPrefixIsAboveTheBaseline()
    {
        Version prefix = Version.Parse(Property("VersionPrefix"));
        Version baseline = Version.Parse(Property("MonadicTypesBaselineVersion").Split('-')[0]);

        Assert.True(prefix > baseline, $"VersionPrefix {prefix} must be above the baseline {baseline}.");
    }

    private static string NewestRelease()
    {
        string changelog = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "CHANGELOG.md"));
        Match release = ReleaseHeading.Match(changelog);
        Assert.True(release.Success, "CHANGELOG.md has no released version heading.");
        return release.Groups["version"].Value;
    }

    private static string Property(string name)
    {
        string props = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "Directory.Build.props"));
        Match match = Regex.Match(
            props,
            $"<{name}>(?<value>[^<]+)</{name}>",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));
        Assert.True(match.Success, $"Directory.Build.props does not set {name}.");
        return match.Groups["value"].Value;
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

    [GeneratedRegex(@"^## \[(?<version>[0-9][^\]]*)\]", RegexOptions.Multiline | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ReleaseHeading { get; }
}
