namespace MonadicTypes.Tooling.Tests;

/// <summary>
/// A comment that cites a decision record is only worth writing if the record opens: renaming an ADR leaves every
/// citation of the old name behind, and nothing else reads comments.
/// </summary>
public sealed class SourceReferenceValidatorTests : IDisposable
{
    /// <summary>
    /// The record folder, assembled at run time so that this file does not itself cite a missing record: the
    /// repository-wide check scans tests/ too.
    /// </summary>
    private static readonly string Folder = string.Join('/', "docs", "adr", string.Empty);
    private static readonly string Record = Folder + "0004-delegate-taking-operations-offer-caller-state-overloads.md";
    private readonly string _root = Directory.CreateTempSubdirectory("mt-docs-adr-").FullName;

    [Fact]
    public void AcceptsAReferenceThatResolves()
    {
        Write(Record, "# Record");
        Write("src/Library/Option.cs", $"// The overload exists for the reason in {Record}.\n");

        SourceReferenceValidator.Validate(_root);
    }

    [Fact]
    public void RejectsADanglingAdrPath()
    {
        Write(Record, "# Record");
        Write("eng/Tool/Program.cs", "// See " + Folder + "0099-a-record-that-was-renamed.md for why.\n");

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => SourceReferenceValidator.Validate(_root));

        Assert.Contains(Folder + "0099-a-record-that-was-renamed.md", error.Message, StringComparison.Ordinal);
        Assert.Contains("Program.cs", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsADanglingPathUnderTests()
    {
        Write(Record, "# Record");
        Write("tests/Suite/Rules.cs", "/// <remarks>" + Folder + "0004-the-old-title.md</remarks>\n");

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => SourceReferenceValidator.Validate(_root));

        Assert.Contains(Folder + "0004-the-old-title.md", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void IgnoresBuildOutput()
    {
        Write(Record, "# Record");
        Write("src/Library/obj/Generated.cs", "// " + Folder + "0099-stale.md\n");
        Write("src/Library/bin/Release/Library.xml", Folder + "0099-stale.md");

        SourceReferenceValidator.Validate(_root);
    }

    [Fact]
    public void RejectsADuplicateAdrNumber()
    {
        Write(Record, "# Record");
        Write(Folder + "0004-a-second-record-with-the-same-number.md", "# Second");

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => SourceReferenceValidator.Validate(_root));

        Assert.Contains("0004", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The repository itself passes, and has records for the numbering check to read; a check pointed at an empty
    /// folder would pass for nothing.
    /// </summary>
    [Fact]
    public void TheRepositoryCitesRecordsThatResolve()
    {
        string repository = RepositoryRoot();

        SourceReferenceValidator.Validate(repository);

        Assert.NotEmpty(Directory.GetFiles(Path.Combine(repository, "docs", "adr"), "0*.md"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string RepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "MonadicTypes.slnx")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private void Write(string relative, string content)
    {
        string path = Path.Combine(_root, relative);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
