using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MonadicTypes.Generators.Tests;

/// <summary>
/// The generator runs on every keystroke in an editor, so an edit that touches no attributed method must reuse
/// every step's previous output, and the code it emits must compile clean in a consumer that treats missing
/// documentation as an error.
/// </summary>
public sealed class ValueFunctionGeneratorIncrementalTests
{
    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the test source is identical on every machine.")]
    private const string Operations = """
namespace Consumer;

/// <summary>Operations with generated callables.</summary>
public static partial class Operations
{
    /// <summary>Widens a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The widened value.</returns>
    [MonadicTypes.GenerateValueFunction]
    public static long Widen(int value) => value;
}
""";

    [Fact]
    public void AnUnrelatedEditReusesEveryStep()
    {
        CSharpCompilation compilation = Compile(Operations);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
                [new ValueFunctionGenerator().AsSourceGenerator()],
                driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true))
            .RunGenerators(compilation, TestContext.Current.CancellationToken);

        CSharpCompilation edited = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            "namespace Consumer; internal static class Unrelated { internal static int Value => 1; }",
            cancellationToken: TestContext.Current.CancellationToken));
        GeneratorRunResult rerun = driver
            .RunGenerators(edited, TestContext.Current.CancellationToken)
            .GetRunResult()
            .Results[0];

        ImmutableArray<IncrementalGeneratorRunStep> steps = rerun.TrackedSteps["ValueFunctionCandidates"];
        Assert.NotEmpty(steps);
        Assert.All(
            steps.SelectMany(static step => step.Outputs),
            static output => Assert.True(
                output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                $"A candidate was recomputed as {output.Reason} after an edit that touched no attributed method."));
        Assert.All(
            rerun.TrackedOutputSteps.SelectMany(static step => step.Value).SelectMany(static step => step.Outputs),
            static output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
    }

    [Fact]
    public void GeneratedCodeCompilesWhenMissingDocumentationIsAnError()
    {
        CSharpCompilation compilation = Compile(Operations)
            .WithOptions(new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                specificDiagnosticOptions: [new KeyValuePair<string, ReportDiagnostic>("CS1591", ReportDiagnostic.Error)]));
        _ = CSharpGeneratorDriver.Create(
                [new ValueFunctionGenerator().AsSourceGenerator()],
                parseOptions: DiagnosedDocumentation)
            .RunGeneratorsAndUpdateCompilation(
                compilation,
                out Compilation output,
                out _,
                TestContext.Current.CancellationToken);

        Assert.DoesNotContain(
            output.GetDiagnostics(TestContext.Current.CancellationToken),
            static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }

    private static readonly CSharpParseOptions DiagnosedDocumentation =
        new(documentationMode: DocumentationMode.Diagnose);

    private static CSharpCompilation Compile(string source) =>
        CSharpCompilation.Create(
            "GeneratorTests",
            [CSharpSyntaxTree.ParseText(
                source,
                DiagnosedDocumentation,
                cancellationToken: TestContext.Current.CancellationToken)],
            [
                .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                    .Split(Path.PathSeparator)
                    .Select(static path => MetadataReference.CreateFromFile(path)),
                MetadataReference.CreateFromFile(typeof(IValueFunction<,>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
}
