using System.Diagnostics.CodeAnalysis;
namespace MonadicTypes.Tooling.Tests;

public sealed class PackParserTests
{
    [Theory]
    [InlineData("0.1.0")]
    [InlineData("1.2.3-preview.1")]
    [InlineData("1.2.3-ci.42")]
    public void SemanticVersionAcceptsValidVersions(string version) =>
        Assert.True(SemanticVersion.IsValid(version));

    [Theory]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("01.2.3")]
    [InlineData("1.02.3")]
    [InlineData("1.2.03")]
    [InlineData("1.2.3-01")]
    [InlineData("1.2.3-alpha..1")]
    [InlineData("1.2.3+")]
    [InlineData("1.2.3+build")]
    [InlineData("1.2.3+build..1")]
    [InlineData("1.2.3+build+other")]
    public void SemanticVersionRejectsInvalidVersions(string version) =>
        Assert.False(SemanticVersion.IsValid(version));

    [Fact]
    public void XmlAttributeMatchesACompleteNameOnly()
    {
        ReadOnlySpan<byte> tag = " packageid=\"wrong\" id = 'correct' excluded=\"wrong\""u8;

        Assert.True(Pack.ReadXmlAttribute(tag, "id"u8).SequenceEqual("correct"u8));
    }

    [Fact]
    public void XmlAttributeRejectsMissingEquals()
    {
        ReadOnlySpan<byte> tag = " id value=\"wrong\""u8;

        Assert.True(Pack.ReadXmlAttribute(tag, "id"u8).IsEmpty);
    }

    [Theory]
    [InlineData("Analyzers")]
    [InlineData("build; analyzers;compile")]
    [InlineData("BUILD,ANALYZERS")]
    public void AnalyzerExclusionAcceptsCompleteTokens(string value) =>
        Assert.True(Pack.ContainsAnalyzersIgnoreCase(System.Text.Encoding.ASCII.GetBytes(value)));

    [Theory]
    [InlineData("NotAnalyzers")]
    [InlineData("AnalyzersSuffix")]
    [InlineData("build;notanalyzers;compile")]
    public void AnalyzerExclusionRejectsSubstrings(string value) =>
        Assert.False(Pack.ContainsAnalyzersIgnoreCase(System.Text.Encoding.ASCII.GetBytes(value)));

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public void OpenApiExclusionRequiresEveryFrameworkGroupToExcludeAnalyzers()
    {
        const string BothGroups = """
            <dependencies>
              <group targetFramework="net10.0">
                <dependency id="Microsoft.AspNetCore.OpenApi" version="10.0.15" exclude="Build,Analyzers" />
              </group>
              <group targetFramework="net11.0">
                <dependency id="Microsoft.AspNetCore.OpenApi" version="11.0.0" exclude="Build,Analyzers" />
              </group>
            </dependencies>
            """;

        Assert.True(HasExclusion(BothGroups, expectedDependencies: 2));
        Assert.False(HasExclusion(BothGroups, expectedDependencies: 3));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public void OpenApiExclusionRejectsAGroupThatKeepsAnalyzers()
    {
        const string OneGroupMissing = """
            <dependencies>
              <group targetFramework="net10.0">
                <dependency id="Microsoft.AspNetCore.OpenApi" version="10.0.15" exclude="Build,Analyzers" />
              </group>
              <group targetFramework="net11.0">
                <dependency id="Microsoft.AspNetCore.OpenApi" version="11.0.0" exclude="Build" />
              </group>
            </dependencies>
            """;

        Assert.False(HasExclusion(OneGroupMissing, expectedDependencies: 2));
    }

    private static bool HasExclusion(string nuspec, int expectedDependencies)
    {
        using MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes(nuspec));
        return Pack.HasOpenApiAnalyzerExclusion(stream, expectedDependencies);
    }
}
