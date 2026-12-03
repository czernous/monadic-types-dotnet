using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Architecture.Tests.CompiledCode;

/// <summary>
/// Rules over the compiled runtime packages. Each rule is also run against a planted fixture in this test
/// assembly, so a rule that silently stops finding anything fails rather than reporting a clean library.
/// </summary>
public sealed class ShippingAssemblyTests
{
    /// <summary>
    /// One type from each runtime package locates its compiled assembly; analyzers and generators are not
    /// runtime code and are covered by their own tests.
    /// </summary>
    public static TheoryData<string> RuntimeAssemblies() =>
    [
        typeof(Result<,>).Assembly.Location,
        typeof(MonadicTypes.Async.AsyncResultExtensions).Assembly.Location,
        typeof(MonadicTypes.Collections.ResultCollectionExtensions).Assembly.Location,
        typeof(ErrorMetrics).Assembly.Location,
        typeof(MonadicTypes.Effects.Effect).Assembly.Location,
        typeof(Error).Assembly.Location,
        typeof(MonadicTypes.Linq.QueryExtensions).Assembly.Location,
        typeof(MonadicTypes.Testing.MonadicAssertions).Assembly.Location,
        typeof(MonadicTypes.AspNetCore.ErrorCatalogMetadata).Assembly.Location,
        typeof(MonadicTypes.AspNetCore.OpenApi.OpenApiServiceCollectionExtensions).Assembly.Location,
    ];

    /// <summary>
    /// Capturing lambdas allowed in shipping code, each with the reason. Keep this empty unless a capture is on
    /// a cold path (registration, document generation, an error path) and removing it would cost clarity for
    /// no measurable gain; a request or composition path never belongs here.
    /// </summary>
    private static readonly HashSet<string> AllowedClosures = new(StringComparer.Ordinal)
    {
        // System.Text.Json source-generator output for the OpenAPI problem-details context, not authored code:
        // its property-metadata initializer captures the options. Runs once per options instance while the
        // document is built. Verified by emitting the generated sources (EmitCompilerGeneratedFiles).
        "MonadicTypes.AspNetCore.OpenApi.ErrorCatalogJsonSerializerContext+<>c__DisplayClass3_0 captures [options]",
    };

    /// <summary>
    /// Reflection members allowed per assembly, each with the reason. The rule reads member references, which
    /// belong to an assembly rather than a call site, so an entry here also hides a hand-written call to the
    /// same member in the same assembly. Keep entries to generated code and re-verify them when they change.
    /// </summary>
    private static readonly HashSet<string> AllowedReflection = new(StringComparer.Ordinal)
    {
        // System.Text.Json source-generator output: the AttributeProviderFactory and
        // ConstructorAttributeProviderFactory lambdas resolve ProblemDetails members only when a caller asks
        // for attribute providers. The generator emits them as NativeAOT-compatible; verified by emitting the
        // generated sources (EmitCompilerGeneratedFiles).
        "MonadicTypes.AspNetCore.OpenApi.dll System.Type.GetConstructor",
        "MonadicTypes.AspNetCore.OpenApi.dll System.Type.GetProperty",
    };

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void RuntimePackagesAllocateNoClosures(string assemblyPath)
    {
        string[] unexpected = [.. CompiledCodeScanner.FindHeapClosures(assemblyPath)
            .Where(static finding => !AllowedClosures.Contains(finding))];
        Assert.True(
            unexpected.Length is 0,
            $"{Path.GetFileName(assemblyPath)} allocates closures. Pass state through a caller-state overload " +
            $"or a static lambda instead:{Environment.NewLine}{string.Join(Environment.NewLine, unexpected)}");
    }

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void RuntimePackagesCallNoReflectionMembers(string assemblyPath)
    {
        string assembly = Path.GetFileName(assemblyPath);
        string[] calls = [.. CompiledCodeScanner.FindReflectionCalls(assemblyPath)
            .Where(call => !AllowedReflection.Contains($"{assembly} {call}"))];
        Assert.True(
            calls.Length is 0,
            $"{Path.GetFileName(assemblyPath)} calls reflection members that defeat trimming and NativeAOT:" +
            Environment.NewLine + string.Join(Environment.NewLine, calls));
    }

    [Fact]
    public void ClosureRuleReportsAPlantedClosure() =>
        Assert.Contains(
            CompiledCodeScanner.FindHeapClosures(typeof(ShippingAssemblyTests).Assembly.Location),
            static finding => finding.Contains(nameof(PlantedViolations), StringComparison.Ordinal)
                && finding.Contains("offset", StringComparison.Ordinal));

    [Fact]
    public void ReflectionRuleReportsAPlantedCall() =>
        Assert.Contains(
            "System.Type.GetMethod",
            CompiledCodeScanner.FindReflectionCalls(typeof(ShippingAssemblyTests).Assembly.Location),
            StringComparer.Ordinal);
}

/// <summary>Deliberate violations the rules above must find in this assembly.</summary>
[SuppressMessage("Usage", "MA0182:Avoid unused internal types", Justification = "Planted for the compiled-code rules to find; the tests read it from metadata and never call it.")]
internal static class PlantedViolations
{
    public static Func<int, int> CapturingLambda(int offset) => value => value + offset;

    public static bool UsesReflection() => typeof(PlantedViolations).GetMethod(nameof(UsesReflection)) is not null;
}
