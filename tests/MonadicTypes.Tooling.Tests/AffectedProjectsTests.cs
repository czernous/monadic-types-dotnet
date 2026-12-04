namespace MonadicTypes.Tooling.Tests;

public sealed class AffectedProjectsTests
{
    [Theory]
    [InlineData(@"..\..\src\MonadicTypes.Collections\MonadicTypes.Collections.csproj")]
    [InlineData("../../src/MonadicTypes.Collections/MonadicTypes.Collections.csproj")]
    public void AReferenceResolvesWhicheverSeparatorItIsWrittenWith(string include)
    {
        ArgumentNullException.ThrowIfNull(include);
        string root = Path.GetFullPath("repository");
        string referencing = Path.Combine(root, "tests", "MonadicTypes.Collections.Tests");

        Assert.Equal(
            Path.Combine("src", "MonadicTypes.Collections", "MonadicTypes.Collections.csproj"),
            AffectedProjects.ReferencedProject(root, referencing, include));
    }

    [Theory]
    [InlineData("tests/MonadicTypes.PackageSmoke/Program.cs")]
    [InlineData("eng/Pack.cs")]
    [InlineData("eng/Pack.proj")]
    [InlineData("eng/TestPackages.cs")]
    [InlineData("eng/TestPackages.proj")]
    public void PackageInfrastructureChangesRunPackageValidation(string path) =>
        Assert.True(AffectedProjects.IsPackageChange(System.Text.Encoding.UTF8.GetBytes(path)));

    [Theory]
    [InlineData("eng/Pack.cs")]
    [InlineData("eng/VerifyLockfiles.cs")]
    [InlineData("eng/MonadicTypes.Tooling/AffectedProjects.cs")]
    public void ToolChangesDoNotRebuildEveryProject(string path) =>
        Assert.False(AffectedProjects.IsGlobalChange(System.Text.Encoding.UTF8.GetBytes(path)));

    [Theory]
    [InlineData("eng/Pack.cs", true)]
    [InlineData("eng/TestPackages.cs", true)]
    [InlineData("eng/SemanticVersion.cs", true)]
    [InlineData("eng/NativeTool.props", true)]
    [InlineData("eng/MonadicTypes.Docs.Tool/DocumentationTool.cs", true)]
    [InlineData("eng/tools/linux-x64/mt-pack", true)]
    [InlineData("eng/tools/win-x64/mt-pack.exe", true)]
    [InlineData("eng/tools/linux-x64/mt-docs", true)]
    [InlineData("eng/tools/win-x64/mt-docs.exe", true)]
    [InlineData("eng/Pack.proj", false)]
    [InlineData("eng/TestPackages.proj", false)]
    public void OnlyCompiledToolInputsRebuildNativeBinaries(string path, bool expected) =>
        Assert.Equal(
            expected,
            AffectedProjects.RequiresToolCompilation(System.Text.Encoding.UTF8.GetBytes(path)));

    [Theory]
    [InlineData("README.md", true)]
    [InlineData("CHANGELOG.md", true)]
    [InlineData("docs/api-reference.md", true)]
    [InlineData("eng/MonadicTypes.Docs.Tool/DocumentationOutput.cs", true)]
    [InlineData("tests/MonadicTypes.Tests/ResultTests.cs", false)]
    public void DocumentationInputsRunDocumentationValidation(string path, bool expected) =>
        Assert.Equal(
            expected,
            AffectedProjects.IsDocumentationChange(System.Text.Encoding.UTF8.GetBytes(path)));

    [Theory]
    [InlineData("Directory.Build.props")]
    [InlineData("MonadicTypes.slnx")]
    [InlineData(".github/workflows/ci.yml")]
    public void RepositoryWideInputsRebuildEveryProject(string path) =>
        Assert.True(AffectedProjects.IsGlobalChange(System.Text.Encoding.UTF8.GetBytes(path)));

    /// <summary>
    /// MSBuild and the compiler read these from any directory above a project, so a copy below the root
    /// changes every project under it while belonging to none of them. Matching only root names left such
    /// a change with zero affected projects, and the pull request built nothing.
    /// </summary>
    /// <param name="path">Repository-relative path of the changed file.</param>
    [Theory]
    [InlineData("src/Directory.Build.targets")]
    [InlineData("tests/Directory.Build.props")]
    [InlineData("src/MonadicTypes/Directory.Packages.props")]
    [InlineData("src/MonadicTypes/.editorconfig")]
    [InlineData(".globalconfig")]
    [InlineData("src/.globalconfig")]
    [InlineData("Directory.Build.rsp")]
    [InlineData("NuGet.Config")]
    [InlineData("tests/nuget.config")]
    [InlineData("tests/global.json")]
    public void BuildConfigurationAtAnyDepthRebuildsEveryProject(string path) =>
        Assert.True(AffectedProjects.IsGlobalChange(System.Text.Encoding.UTF8.GetBytes(path)));

    [Theory]
    [InlineData("src/MonadicTypes/Result.cs")]
    [InlineData("src/MonadicTypes/MonadicTypes.csproj")]
    [InlineData("docs/Directory.Build.props.md")]
    [InlineData("src/MonadicTypes/NotDirectory.Build.props")]
    public void SourceFilesAndLookalikesAreNotRepositoryWide(string path) =>
        Assert.False(AffectedProjects.IsGlobalChange(System.Text.Encoding.UTF8.GetBytes(path)));
}
