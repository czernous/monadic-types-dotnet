using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace MonadicTypes.Analyzers.Tests;

public sealed class OptionNullComparisonAnalyzerTests
{
    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsBothNullComparisonDirections()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static bool CheckValue(Option<int> option) => option == null || null != option;
    static bool CheckReference(Option<string> option) => option != null || null == option;
}
""", new OptionNullComparisonAnalyzer());

        Assert.Equal(4, diagnostics.Count(static diagnostic =>
            string.Equals(diagnostic.Id, OptionNullComparisonAnalyzer.DiagnosticId, StringComparison.Ordinal)));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task LeavesExplicitOptionChecksAndNullableValuesAlone()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static bool Check(Option<int> option, int? value) => option.IsNone || option.IsSome || value == null;
}
""", new OptionNullComparisonAnalyzer());

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, OptionNullComparisonAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsMapThatCreatesNestedResult()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Result<Result<int, string>, string> Check(Result<int, string> result) =>
        result.Map(static value => Result<int, string>.Ok(value + 1));
}
""", new NestedRailwayAnalyzer());

        Assert.Contains(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task LeavesBindAndFlatMapValuesAlone()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Result<int, string> Check(Result<int, string> result) =>
        result.Bind(static value => Result<int, string>.Ok(value + 1));
}
""", new NestedRailwayAnalyzer());

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsNestedOptionProjection()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Option<Option<int>> Check(Option<int> option) =>
        option.Map(static value => Option<int>.Some(value + 1));
}
""", new NestedRailwayAnalyzer());

        Assert.Contains(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsNestedResultCombinationProjection()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Result<Result<int, string>, string> Check(
        Result<int, string> first,
        Result<int, string> second) =>
        ResultCombination.Map(first, second, static (left, right) =>
            Result<int, string>.Ok(left + right));
}
""", new NestedRailwayAnalyzer());

        Assert.Contains(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsNestedResultErrorProjection()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Result<int, Result<int, string>> Check(Result<int, string> result) =>
        result.MapError(static error => Result<int, string>.Fail(error));
}
""", new NestedRailwayAnalyzer());

        Assert.Contains(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task LeavesBindErrorAlone()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
using MonadicTypes;
static class Sample
{
    static Result<int, string> Check(Result<int, string> result) =>
        result.BindError(static _ => Result<int, string>.Ok(42));
}
""", new NestedRailwayAnalyzer());

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("pending.Map(static value => Result<int, string>.Ok(value + 1))")]
    [InlineData("pending.Result.MapAsync(static value => ValueTask.FromResult(Result<int, string>.Ok(value)))")]
    [InlineData("pending.Result.MapTaskAsync(static value => Task.FromResult(Result<int, string>.Ok(value)))")]
    [InlineData("ValueTask.FromResult(pending.Result.Select(static value => Result<int, string>.Ok(value)))")]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task ReportsANestedRailwayFromTheLibrarysExtensionOperators(string expression)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync($$"""
using System.Threading.Tasks;
using MonadicTypes;
using MonadicTypes.Async;
using MonadicTypes.Linq;
static class Sample
{
    static object Check(ValueTask<Result<int, string>> pending) => {{expression}};
}
""", new NestedRailwayAnalyzer());

        _ = Assert.Single(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("pending.Map(static value => value + 1)")]
    [InlineData("pending.Result.MapAsync(static value => ValueTask.FromResult(value + 1))")]
    [InlineData("ValueTask.FromResult(pending.Result.Select(static value => value + 1))")]
    [InlineData("pending.Result.BindAsync(static value => ValueTask.FromResult(Result<int, string>.Ok(value)))")]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task LeavesTheLibrarysExtensionOperatorsAloneWhenNothingNests(string expression)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync($$"""
using System.Threading.Tasks;
using MonadicTypes;
using MonadicTypes.Async;
using MonadicTypes.Linq;
static class Sample
{
    static object Check(ValueTask<Result<int, string>> pending) => {{expression}};
}
""", new NestedRailwayAnalyzer());

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    /// <summary>
    /// A Result whose value may be absent (<c language="csharp">Result&lt;Option&lt;T&gt;, E&gt;</c>), and an Option whose value may
    /// have failed (<c language="csharp">Option&lt;Result&lt;T, E&gt;&gt;</c>), are documented composition models, not a missing
    /// Bind: <c language="csharp">Result.Bind</c> cannot flatten an Option, nor <c language="csharp">Option.Bind</c> a Result,
    /// so recommending one would send the reader to an operator that does not apply (issue #25).
    /// </summary>
    /// <param name="expression">A projection whose payload is the other railway.</param>
    /// <returns>A task that completes when the analyzer has run.</returns>
    [Theory]
    [InlineData("result.Map(static value => Option<int>.Some(value))")]
    [InlineData("option.Map(static value => Result<int, string>.Ok(value))")]
    [InlineData("result.MapError(static error => Option<string>.Some(error))")]
    [InlineData("pending.Map(static value => Option<int>.Some(value))")]
    [InlineData("pending.Result.MapAsync(static value => ValueTask.FromResult(Option<int>.Some(value)))")]
    [InlineData("ResultCombination.Map(result, result, static (left, right) => Option<int>.Some(left + right))")]
    [InlineData("result.Select(static value => Option<int>.Some(value))")]
    [InlineData("result.Map(static value => Result<int, long>.Ok(value))")]
    [InlineData("result.MapError(static error => Result<long, string>.Ok(error.Length))")]
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source and its expected positions are identical on every machine.")]
    public async Task LeavesACrossRailwayPayloadAlone(string expression)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync($$"""
using System.Threading.Tasks;
using MonadicTypes;
using MonadicTypes.Async;
using MonadicTypes.Linq;
static class Sample
{
    static object Check(Result<int, string> result, Option<int> option, ValueTask<Result<int, string>> pending) => {{expression}};
}
""", new NestedRailwayAnalyzer());

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, NestedRailwayAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        DiagnosticAnalyzer analyzer)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "AnalyzerTests",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            PlatformReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(compilation.GetDiagnostics(TestContext.Current.CancellationToken), static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        CompilationWithAnalyzers analyzed = compilation.WithAnalyzers([analyzer]);
        return await analyzed.GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }

    private static readonly ImmutableArray<PortableExecutableReference> PlatformReferences =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(static path => MetadataReference.CreateFromFile(path)),
        MetadataReference.CreateFromFile(typeof(Option<>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(MonadicTypes.Async.AsyncResultExtensions).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(MonadicTypes.Linq.QueryExtensions).Assembly.Location),
    ];
}
