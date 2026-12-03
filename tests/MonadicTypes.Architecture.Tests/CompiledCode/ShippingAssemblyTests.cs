using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Architecture.Tests.CompiledCode;

/// <summary>
/// Rules over the compiled runtime packages. Each rule is also run against a planted fixture in this test
/// assembly, so a rule that silently stops finding anything fails rather than reporting a clean library.
/// </summary>
public sealed class ShippingAssemblyTests
{
    private const string ThisAssembly = "MonadicTypes.Architecture.Tests";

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

    /// <summary>
    /// Synchronous reads of a task's result that cannot block, keyed
    /// <c language="text">Assembly Caller -&gt; Target</c>, each with the reason. Shrink-only: an entry the scan
    /// no longer finds fails <see cref="RuntimePackagesNeverBlock"/>, so the list cannot go stale. A read belongs
    /// here only when a completed-task check guards every path to it. Overloads share a caller name, so one
    /// entry covers every overload of that name.
    /// </summary>
    private static readonly Dictionary<string, string> KnownBlockingFastPaths = new(StringComparer.Ordinal)
    {
        [$"{AsyncPackage} AsyncResultExtensions.CompleteMap -> {ValueTaskResult}"] =
            "pending.Result is the true arm of pending.IsCompletedSuccessfully ? ... : AwaitMap(...).",
        [$"{AsyncPackage} AsyncResultExtensions.MapSource -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindSource -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindErrorSource -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.MapSourceAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.MapSourceTaskAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindSourceAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindSourceTaskAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindErrorSourceAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{AsyncPackage} AsyncResultExtensions.BindErrorSourceTaskAsync -> {ValueTaskResult}"] = SourceGuard,
        [$"{EffectsPackage} Effect.TryAsync -> {ValueTaskResult}"] = PendingGuard,
        [$"{EffectsPackage} Effect.TryTaskAsync -> System.Threading.Tasks.Task`1.get_Result"] =
            PendingGuard + " The Task<T>.Result read also carries a member-scoped RS0030 suppression for the same reason.",
        [$"{EffectsPackage} ResultEffectExtensions.TryMapAsync -> {ValueTaskResult}"] = PendingGuard,
        [$"{EffectsPackage} ResultEffectExtensions.TryTapAsync -> System.Runtime.CompilerServices.ValueTaskAwaiter.GetResult"] =
            "pending.GetAwaiter().GetResult() runs inside if (pending.IsCompletedSuccessfully); it observes the " +
            "completed ValueTask once, as CA2012 requires, and never blocks.",
    };

    /// <summary>
    /// <c language="csharp">System.Linq</c> calls in shipping code that a fix row removes, keyed like the
    /// findings. Shrink-only, the same way as <see cref="KnownBlockingFastPaths"/>.
    /// </summary>
    private static readonly Dictionary<string, string> KnownLinqCalls = new(StringComparer.Ordinal);

    private const string AsyncPackage = "MonadicTypes.Async";
    private const string EffectsPackage = "MonadicTypes.Effects";
    private const string ValueTaskResult = "System.Threading.Tasks.ValueTask`1.get_Result";

    private const string SourceGuard =
        "Every overload reads source.Result only in the true arm of source.IsCompletedSuccessfully ? ... : Await...(...).";

    private const string PendingGuard =
        "pending.Result is read only inside if (pending.IsCompletedSuccessfully), the completed fast path that " +
        "returns without an async state machine.";

    [Fact]
    public void RuntimeAssembliesCoverEveryRuntimeProject()
    {
        string source = Path.Combine(RepositoryRoot(), "src");
        string[] projects = [.. Directory.GetDirectories(source)
            .Select(static directory => Path.GetFileName(directory))
            .Where(static name => !name.Contains(".Analyzers", StringComparison.Ordinal)
                && !name.Contains(".Generators", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];
        string[] scanned = [.. RuntimeAssemblies()
            .Select(static row => Path.GetFileNameWithoutExtension(row.Data))
            .Order(StringComparer.Ordinal)];

        Assert.Equal(10, projects.Length);
        Assert.Equal(projects, scanned);
    }

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void ScannerReadsMethodBodies(string assemblyPath) =>
        Assert.NotEmpty(CompiledCodeScanner.ReadCallSites(assemblyPath));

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

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void RuntimePackagesCaptureNoThis(string assemblyPath)
    {
        ImmutableArray<string> captures = CompiledCodeScanner.FindThisCapturingLambdas(assemblyPath);
        Assert.True(
            captures.IsEmpty,
            $"{Path.GetFileName(assemblyPath)} creates delegates over lambdas that capture this, which allocate " +
            $"a delegate on every call. Make the lambda static and pass the state:{Environment.NewLine}" +
            string.Join(Environment.NewLine, captures));
    }

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void RuntimePackagesNeverBlock(string assemblyPath) =>
        AssertOnlyKnown(
            assemblyPath,
            CompiledCodeScanner.FindBlockingWaits(assemblyPath),
            KnownBlockingFastPaths,
            nameof(KnownBlockingFastPaths),
            "blocks on a task. Await it, or read it only behind a completed-task check");

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void RuntimePackagesUseNoLinq(string assemblyPath) =>
        AssertOnlyKnown(
            assemblyPath,
            CompiledCodeScanner.FindLinqCalls(assemblyPath),
            KnownLinqCalls,
            nameof(KnownLinqCalls),
            "calls System.Linq, which allocates enumerators and delegates that an explicit loop does not");

    /// <summary>
    /// Fails on a finding the list does not name, and on a listed entry for this assembly the scan no longer
    /// finds, so a shrink-only list cannot keep an entry after its fix lands.
    /// </summary>
    /// <param name="assemblyPath">Path of the scanned assembly.</param>
    /// <param name="findings">What the rule found in it.</param>
    /// <param name="known">The rule's shrink-only list of accepted findings, each with its reason.</param>
    /// <param name="listName">Name of that list, for the failure message.</param>
    /// <param name="problem">What an unexpected finding does wrong, for the failure message.</param>
    private static void AssertOnlyKnown(
        string assemblyPath,
        ImmutableArray<string> findings,
        Dictionary<string, string> known,
        string listName,
        string problem)
    {
        string assembly = Path.GetFileNameWithoutExtension(assemblyPath);
        string[] unexpected = [.. findings.Where(finding => !known.ContainsKey(finding))];
        string[] stale = [.. known.Keys.Where(key =>
            key.StartsWith(assembly + " ", StringComparison.Ordinal) && !findings.Contains(key, StringComparer.Ordinal))];

        Assert.True(
            unexpected.Length is 0,
            $"{assembly} {problem}:{Environment.NewLine}{string.Join(Environment.NewLine, unexpected)}");
        Assert.True(
            stale.Length is 0,
            $"{listName} lists findings {assembly} no longer has; remove them:{Environment.NewLine}" +
            string.Join(Environment.NewLine, stale));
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

    [Fact]
    public void ThisCaptureRuleReportsOnlyThePlantedLambda() =>
        Assert.Equal(
            [$"{ThisAssembly} PlantedViolations+ThisCapture.Capture"],
            PlantedFindings(CompiledCodeScanner.FindThisCapturingLambdas(typeof(ShippingAssemblyTests).Assembly.Location)));

    [Fact]
    public void BlockingRuleReportsEveryPlantedWaitAndNoAwait() =>
        Assert.Equal(
            [
                $"{ThisAssembly} PlantedViolations.BlocksOnAwaiter -> System.Runtime.CompilerServices.TaskAwaiter`1.GetResult",
                $"{ThisAssembly} PlantedViolations.BlocksOnTask -> System.Threading.Tasks.Task.Wait",
                $"{ThisAssembly} PlantedViolations.BlocksOnTaskResult -> System.Threading.Tasks.Task`1.get_Result",
                $"{ThisAssembly} PlantedViolations.BlocksOnValueTask -> System.Threading.Tasks.ValueTask`1.get_Result",
            ],
            PlantedFindings(CompiledCodeScanner.FindBlockingWaits(typeof(ShippingAssemblyTests).Assembly.Location)));

    /// <summary>
    /// Proves the state-machine exemption is exercised rather than vacuous: the compiled
    /// <see langword="await"/> is present in the call sites and absent from the findings.
    /// </summary>
    [Fact]
    public void BlockingRuleExemptsTheCompiledAwait()
    {
        string path = typeof(ShippingAssemblyTests).Assembly.Location;
        const string compiledAwait = $"{ThisAssembly} {nameof(PlantedViolations)}.{nameof(PlantedViolations.AwaitsTask)} -> " +
            "System.Runtime.CompilerServices.ConfiguredTaskAwaitable`1+ConfiguredTaskAwaiter.GetResult";

        Assert.Contains(compiledAwait, CompiledCodeScanner.ReadCallSites(path), StringComparer.Ordinal);
        Assert.DoesNotContain(compiledAwait, CompiledCodeScanner.FindBlockingWaits(path), StringComparer.Ordinal);
    }

    [Fact]
    public void LinqRuleReportsOnlyThePlantedCall() =>
        Assert.Equal(
            [$"{ThisAssembly} PlantedViolations.CountsWithLinq -> System.Linq.Enumerable.Count"],
            PlantedFindings(CompiledCodeScanner.FindLinqCalls(typeof(ShippingAssemblyTests).Assembly.Location)));

    private static string[] PlantedFindings(ImmutableArray<string> findings) =>
    [.. findings
        .Where(static finding => finding.StartsWith($"{ThisAssembly} {nameof(PlantedViolations)}", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)];

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MonadicTypes.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }
}

/// <summary>Deliberate violations the rules above must find in this assembly.</summary>
[SuppressMessage("Usage", "MA0182:Avoid unused internal types", Justification = "Planted for the compiled-code rules to find; the tests read it from metadata and never call it.")]
internal static class PlantedViolations
{
    public static Func<int, int> CapturingLambda(int offset) => value => value + offset;

    public static bool UsesReflection() => typeof(PlantedViolations).GetMethod(nameof(UsesReflection)) is not null;

    public static void BlocksOnTask(Task task) => task.Wait(TestContext.Current.CancellationToken);

    public static int BlocksOnTaskResult(Task<int> task) => task.Result;

    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "Planted violation: the blocking rule must find this synchronous ValueTask read in compiled metadata; the tests never call it.")]
    public static int BlocksOnValueTask(ValueTask<int> task) => task.Result;

    public static int BlocksOnAwaiter(Task<int> task) => task.GetAwaiter().GetResult();

    /// <summary>
    /// The compiler's own <c language="csharp">GetResult</c> after an <see langword="await"/> is not a blocking
    /// wait and must not be reported.
    /// </summary>
    /// <param name="task">The task awaited.</param>
    /// <returns>The task's result plus one.</returns>
    public static async Task<int> AwaitsTask(Task<int> task) => await task.ConfigureAwait(false) + 1;

    public static int CountsWithLinq(int[] values) => values.Count(static value => value > 0);

    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Planted violation: the this-capture rule reads this type from compiled metadata; it is never instantiated.")]
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "Planted violation: the this-capture rule reads this type from compiled metadata; it is never instantiated.")]
    internal sealed class ThisCapture(int offset)
    {
        public Func<int, int> Capture() => value => value + offset;
    }
}
