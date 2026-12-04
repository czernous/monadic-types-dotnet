using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// The generated-documentation gate must fail on stale or missing output; a verifier that only ever passes is
/// indistinguishable from one that checks nothing.
/// </summary>
public sealed class DocumentationVerifyTests : IDisposable
{
    private const string Index = "<!-- BEGIN GENERATED API INDEX -->\nindex v2\n<!-- END GENERATED API INDEX -->";
    private const string FixtureId =
        "M:MonadicTypes.Tooling.Tests.DocumentationCompletenessFixture.Total``1(``0,System.Int32)";
    private const string ExtensionId =
        "M:MonadicTypes.Tooling.Tests.ExtensionBlockDocumentationFixture.Identity``1(``0)";
    private const string ExtensionSkeleton =
        "M:MonadicTypes.Tooling.Tests.ExtensionBlockDocumentationFixture.&lt;G&gt;$Probe`1.Identity";
    private const string ExtensionMarker =
        "T:MonadicTypes.Tooling.Tests.ExtensionBlockDocumentationFixture.&lt;G&gt;$Probe`1.&lt;M&gt;$Marker";
    private const string SkeletonMember =
        "<member name=\"" + ExtensionSkeleton + "\"><summary>Returns the receiver.</summary>"
        + "<returns>The receiver.</returns><example><code>int same = 3.Identity();</code></example></member>";
    private const string MarkerMember =
        "<member name=\"" + ExtensionMarker + "\"><typeparam name=\"T\">Receiver type.</typeparam>"
        + "<param name=\"value\">Receiver.</param></member>";
    private const string Summary = "<summary>Totals an order.</summary>";
    private const string TypeParameter = "<typeparam name=\"T\">Order type.</typeparam>";
    private const string OrderParameter = "<param name=\"order\">Order to total.</param>";
    private const string QuantityParameter = "<param name=\"quantity\">Units ordered.</param>";
    private const string Returns = "<returns>The total.</returns>";
    private const string Example = "<example><code language=\"csharp\">int total = Total(order, 2);</code></example>";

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

    /// <summary>
    /// The control for the rejections below: without it, a validator that rejected every member would pass them all.
    /// </summary>
    [Fact]
    public void AcceptsACompletelyDocumentedMember() =>
        ModelFor(FixtureId, Summary + TypeParameter + OrderParameter + QuantityParameter + Returns + Example)
            .Validate();

    [Fact]
    public void RejectsMissingParam()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(FixtureId, Summary + TypeParameter + OrderParameter + Returns + Example).Validate);

        Assert.Contains(FixtureId, error.Message, StringComparison.Ordinal);
        Assert.Contains("<param name=\"quantity\">", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("<param name=\"order\">", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsMissingTypeParam()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(FixtureId, Summary + OrderParameter + QuantityParameter + Returns + Example).Validate);

        Assert.Contains("<typeparam name=\"T\">", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsMissingReturns()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(FixtureId, Summary + TypeParameter + OrderParameter + QuantityParameter + Example).Validate);

        Assert.Contains(FixtureId, error.Message, StringComparison.Ordinal);
        Assert.Contains("<returns>", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsMissingExample()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(FixtureId, Summary + TypeParameter + OrderParameter + QuantityParameter + Returns).Validate);

        Assert.Contains(FixtureId, error.Message, StringComparison.Ordinal);
        Assert.Contains("<example>", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// An example written as prose shows the reader nothing they can paste, so the check asks for code rather than
    /// for the element alone.
    /// </summary>
    [Fact]
    public void RejectsAnExampleWithoutCode()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(
                FixtureId,
                Summary + TypeParameter + OrderParameter + QuantityParameter + Returns
                + "<example>Total an order.</example>").Validate);

        Assert.Contains("<example>", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// An extension member's receiver and block type parameters are documented once, on the extension block, and the
    /// compiler emits those on a marker type rather than on the member; reading only the member would demand
    /// documentation the language gives no place to write.
    /// </summary>
    [Fact]
    public void AcceptsAnExtensionMemberWhoseReceiverIsDocumentedOnItsBlock() =>
        ModelFor(
            ExtensionId,
            $"<inheritdoc cref=\"{ExtensionSkeleton}\"/>",
            SkeletonMember + MarkerMember).Validate();

    [Fact]
    public void RejectsAnExtensionMemberWhoseBlockIsUndocumented()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(
            ModelFor(
                ExtensionId,
                $"<inheritdoc cref=\"{ExtensionSkeleton}\"/>",
                SkeletonMember).Validate);

        Assert.Contains("<param name=\"value\">", error.Message, StringComparison.Ordinal);
        Assert.Contains("<typeparam name=\"T\">", error.Message, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private DocumentationModel ModelFor(string id, string documentation, string otherMembers = "")
    {
        string path = Write(
            "fixture.xml",
            $"<doc><members><member name=\"{id}\">{documentation}</member>{otherMembers}</members></doc>");
        List<DocumentedMember> members = XmlDocumentationReader.Read(
            typeof(DocumentationVerifyTests).Assembly.Location,
            path);
        DocumentedMember member = Assert.Single(members, candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal));
        return new DocumentationModel
        {
            Packages =
            [
                new PackageDocumentation
                {
                    PackageId = "MonadicTypes",
                    ProjectName = "MonadicTypes",
                    RepositoryUrl = "https://example.invalid/repository",
                    Members = [member],
                },
            ],
        };
    }

    private string Write(string name, string content)
    {
        string path = Path.Combine(_root, name);
        File.WriteAllText(path, content);
        return path;
    }
}

[SuppressMessage("Maintainability", "CA1515:Consider making public types internal", Justification = "Documentation fixture: the tool under test reads this type from metadata, so its shape is the input being tested.")]
public static class DocumentationCompletenessFixture
{
    public static int Total<T>(T order, int quantity) => order is null ? 0 : quantity;
}
