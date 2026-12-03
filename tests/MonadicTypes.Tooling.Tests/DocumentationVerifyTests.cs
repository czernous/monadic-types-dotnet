namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// The generated-documentation gate must fail on stale or missing output; a verifier that only ever passes is
/// indistinguishable from one that checks nothing.
/// </summary>
public sealed class DocumentationVerifyTests : IDisposable
{
    private const string Index = "<!-- BEGIN GENERATED API INDEX -->\nindex v2\n<!-- END GENERATED API INDEX -->";
    private readonly string _root = Directory.CreateTempSubdirectory("mt-docs-verify-").FullName;

    [Fact]
    public void VerifyFailsOnStaleOutputAndLeavesTheFileUnchanged()
    {
        string path = Write("api-reference.md", "old reference");

        Assert.False(DocumentationTool.WriteOrVerify(path, "new reference", write: false));
        Assert.Equal("old reference", File.ReadAllText(path));
    }

    [Fact]
    public void VerifyPassesOnCurrentOutput()
    {
        string path = Write("api-reference.md", "current reference");

        Assert.True(DocumentationTool.WriteOrVerify(path, "current reference", write: false));
    }

    [Fact]
    public void GenerateRewritesStaleOutput()
    {
        string path = Write("api-reference.md", "old reference");

        Assert.True(DocumentationTool.WriteOrVerify(path, "new reference", write: true));
        Assert.Equal("new reference", File.ReadAllText(path));
    }

    [Fact]
    public void VerifyFailsWhenTheGeneratedIndexInAReadmeIsStale()
    {
        string path = Write(
            "README.md",
            "# Package\n\n<!-- BEGIN GENERATED API INDEX -->\nindex v1\n<!-- END GENERATED API INDEX -->\n");

        Assert.False(DocumentationTool.UpdateReadme(path, Index, model: null, write: false));
    }

    [Fact]
    public void VerifyFailsWhenAReadmeIsMissing() =>
        Assert.False(DocumentationTool.UpdateReadme(
            Path.Combine(_root, "MonadicTypes.Missing.md"),
            Index,
            model: null,
            write: false));

    [Fact]
    public void AnIncompleteGeneratedMarkerIsRefused()
    {
        string path = Write("README.md", "# Package\n\n<!-- BEGIN GENERATED API INDEX -->\nno end marker\n");

        _ = Assert.Throws<InvalidDataException>(
            () => DocumentationTool.UpdateReadme(path, Index, model: null, write: false));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Write(string name, string content)
    {
        string path = Path.Combine(_root, name);
        File.WriteAllText(path, content);
        return path;
    }
}
