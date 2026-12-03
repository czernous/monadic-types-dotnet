using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using MonadicTypes.TestAnalyzers;

namespace MonadicTypes.TestAnalyzers.Tests;

public sealed class HostDisposalAnalyzerTests
{
    // Stand-ins for the hosting types, so the snippets compile without the ASP.NET Core shared framework.
    private const string HostingStubs = """
namespace Microsoft.Extensions.Hosting
{
    public interface IHost : System.IDisposable, System.IAsyncDisposable { }
}
namespace Microsoft.AspNetCore.Builder
{
    public sealed class WebApplication : Microsoft.Extensions.Hosting.IHost
    {
        public void Dispose() { }
        public System.Threading.Tasks.ValueTask DisposeAsync() => default;
    }
    public sealed class WebApplicationBuilder
    {
        public WebApplication Build() => new();
    }
}
namespace Microsoft.AspNetCore.TestHost
{
    public sealed class TestServer : System.IDisposable
    {
        public void Dispose() { }
    }
}
""";

    [Theory]
    [InlineData("using var app = builder.Build();")]
    [InlineData("using Microsoft.AspNetCore.Builder.WebApplication app = builder.Build();")]
    [InlineData("var app = builder.Build();")]
    public async Task ReportsAHostNotDisposedAsynchronously(string declaration)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(Snippet(declaration));

        Assert.Single(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, HostDisposalAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReportsATestServerNotDisposedAsynchronously()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(HostingStubs + """
static class Sample
{
    static void Run()
    {
        using var server = new Microsoft.AspNetCore.TestHost.TestServer();
    }
}
""");

        Assert.Single(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, HostDisposalAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AcceptsAwaitUsing()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(Snippet("await using var app = builder.Build();"));

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, HostDisposalAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LeavesOtherDisposablesAlone()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(HostingStubs + """
static class Sample
{
    static void Run()
    {
        using var stream = new System.IO.MemoryStream();
    }
}
""");

        Assert.DoesNotContain(diagnostics, static diagnostic =>
            string.Equals(diagnostic.Id, HostDisposalAnalyzer.DiagnosticId, StringComparison.Ordinal));
    }

    private static string Snippet(string declaration) => HostingStubs + $$"""
static class Sample
{
    static async System.Threading.Tasks.Task Run(Microsoft.AspNetCore.Builder.WebApplicationBuilder builder)
    {
        {{declaration}}
        await System.Threading.Tasks.Task.CompletedTask;
    }
}
""";

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(static path => MetadataReference.CreateFromFile(path))],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        ImmutableArray<Diagnostic> compileErrors = [.. compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
        Assert.Empty(compileErrors);

        return await compilation
            .WithAnalyzers([new HostDisposalAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }
}
