using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MonadicTypes.Analyzers.Tests;

/// <summary>
/// The point of the union declarations is that the compiler reports a <c language="csharp">switch</c> over the case
/// types that forgets one (docs/adr/0016-union-cases-are-opt-in.md). Compiled here rather than in a suite, because
/// the outcome under test is a diagnostic, and a suite that produced it would not build.
/// </summary>
public sealed class UnionExhaustivenessTests
{
    [Fact]
    public void AResultSwitchMissingFailIsReported() =>
        Assert.Contains("Fail<string>", NotExhaustive("Result<int, string> r", "r switch { Ok<int> o => o.Value }"), StringComparison.Ordinal);

    [Fact]
    public void AResultSwitchMissingOkIsReported() =>
        Assert.Contains("Ok<int>", NotExhaustive("Result<int, string> r", "r switch { Fail<string> f => f.Error.Length }"), StringComparison.Ordinal);

    [Fact]
    public void AnOptionSwitchMissingNoneIsReported() =>
        Assert.Contains("None", NotExhaustive("Option<int> o", "o switch { Some<int> s => s.Value }"), StringComparison.Ordinal);

    [Fact]
    public void ACompleteSwitchIsNotReported()
    {
        Assert.Empty(NotExhaustive("Result<int, string> r", "r switch { Ok<int> o => o.Value, Fail<string> f => f.Error.Length }"));
        Assert.Empty(NotExhaustive("Option<int> o", "o switch { Some<int> s => s.Value, None => 0 }"));
    }

    /// <summary>The CS8509 messages a one-expression method over <paramref name="parameter"/> produces.</summary>
    /// <param name="parameter">The method's one parameter, declared as in source.</param>
    /// <param name="expression">The method's body.</param>
    /// <returns>The CS8509 messages, one per line; empty when the switch is exhaustive.</returns>
    private static string NotExhaustive(string parameter, string expression)
    {
        string source =
            $"using MonadicTypes; using MonadicTypes.Cases; static class Sample {{ static int Check({parameter}) => {expression}; }}";
        CSharpCompilation compilation = CSharpCompilation.Create(
            "UnionExhaustiveness",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp15), cancellationToken: TestContext.Current.CancellationToken)],
            PlatformReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        ImmutableArray<Diagnostic> diagnostics = compilation.GetDiagnostics(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        return string.Join(
            Environment.NewLine,
            diagnostics
                .Where(static diagnostic => string.Equals(diagnostic.Id, "CS8509", StringComparison.Ordinal))
                .Select(static diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)));
    }

    private static readonly ImmutableArray<PortableExecutableReference> PlatformReferences =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(static path => MetadataReference.CreateFromFile(path)),
        MetadataReference.CreateFromFile(typeof(Option<>).Assembly.Location),
    ];
}
