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

    /// <summary>
    /// The one source break the union declaration makes on .NET 11, pinned so it is a recorded decision rather than a
    /// surprise (docs/adr/0016-union-cases-are-opt-in.md): a union's type patterns are checked against its cases, so
    /// matching a result or option against its own type no longer compiles. Property and positional patterns are
    /// untouched.
    /// </summary>
    /// <param name="parameter">The method's one parameter.</param>
    /// <param name="expression">A pattern over it.</param>
    /// <param name="refused">Whether the compiler now refuses it (CS8121).</param>
    [Theory]
    [InlineData("Result<int, string> r", "r is Result<int, string> same", true)]
    [InlineData("Option<int> o", "o is Option<int> same", true)]
    [InlineData("Result<int, string> r", "r is { IsSuccess: true }", false)]
    [InlineData("Option<int> o", "o is { HasValue: true }", false)]
    [InlineData("Result<int, string> r", "r is (true, 7, _)", false)]
    public void ASelfTypePatternIsTheOneSourceBreak(string parameter, string expression, bool refused)
    {
        string source =
            $"using MonadicTypes; static class Sample {{ static bool Check({parameter}) => {expression}; }}";
        CSharpCompilation compilation = CSharpCompilation.Create(
            "UnionSelfPattern",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp15), cancellationToken: TestContext.Current.CancellationToken)],
            PlatformReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        bool cs8121 = compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Any(static diagnostic => string.Equals(diagnostic.Id, "CS8121", StringComparison.Ordinal));

        Assert.Equal(refused, cs8121);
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
