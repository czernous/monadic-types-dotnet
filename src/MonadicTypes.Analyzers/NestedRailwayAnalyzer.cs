using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace MonadicTypes.Analyzers;

/// <summary>Reports a direct Map projection that creates another Result or Option.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NestedRailwayAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic identifier for nested railway projections.</summary>
    public const string DiagnosticId = "MT0002";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Use Bind for a railway-returning projection",
        "{0} creates nested {1}; use {2} when the projection already returns a railway value",
        "MonadicTypes.Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A Map projection that returns the same railway - a Result from a Result, an Option from an Option - or a MapError projection that returns a Result, usually indicates a missing Bind or BindError. A Result holding an Option, or an Option holding a Result, is a composition model and is not reported. Suppress MT0002 when same-railway nesting is intentional.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        string methodName = invocation.TargetMethod.Name;
        INamedTypeSymbol owner = invocation.TargetMethod.ContainingType;
        string? replacement = methodName switch
        {
            "Map" when IsMapOwner(owner) || IsLibraryExtension(owner) => "Bind",
            "MapAsync" when IsLibraryExtension(owner) => "BindAsync",
            "MapTaskAsync" when IsLibraryExtension(owner) => "BindTaskAsync",
            "Select" when IsLibraryExtension(owner) => "SelectMany",
            "MapError" when IsResultType(owner) || IsLibraryExtension(owner) => "BindError",
            _ => null,
        };
        if (replacement is null)
        {
            return;
        }

        bool isErrorMap = string.Equals(methodName, "MapError", StringComparison.Ordinal);
        if (Unwrapped(invocation.Type) is not INamedTypeSymbol outer
            || !IsMonadicType(outer)
            || outer.TypeArguments.Length <= (isErrorMap ? 1 : 0)
            || outer.TypeArguments[isErrorMap ? 1 : 0] is not INamedTypeSymbol inner
            || !IsMonadicType(inner)
            || !string.Equals(inner.Name, outer.Name, StringComparison.Ordinal)
            || !FlattensInto(outer, inner, isErrorMap))
        {
            // Only same-railway nesting is reported: Bind flattens a Result into a Result and an Option into an
            // Option, and BindError a Result in the error slot. Result<Option<T>, E> and Option<Result<T, E>> are
            // documented composition models that no Bind can flatten, so recommending one would be wrong.
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            invocation.Syntax.GetLocation(),
            methodName,
            inner.Name,
            replacement));
    }

    /// <summary>
    /// Whether Bind (or BindError) could flatten <paramref name="inner"/> into <paramref name="outer"/>: a Result's
    /// Bind keeps the error type and BindError keeps the value type, so the other argument must already match, or the
    /// operator the diagnostic recommends would not compile. An Option has one argument and always matches.
    /// </summary>
    /// <param name="outer">The railway the projection returns into.</param>
    /// <param name="inner">The railway the projection produces.</param>
    /// <param name="isErrorMap">Whether the projection is a MapError, which BindError flattens.</param>
    /// <returns><see langword="true"/> when the recommended operator would accept the projection.</returns>
    private static bool FlattensInto(INamedTypeSymbol outer, INamedTypeSymbol inner, bool isErrorMap)
    {
        if (outer.Arity != 2)
        {
            return true;
        }

        int kept = isErrorMap ? 0 : 1;
        return SymbolEqualityComparer.Default.Equals(outer.TypeArguments[kept], inner.TypeArguments[kept]);
    }

    /// <summary>The awaited type of a <c language="csharp">ValueTask&lt;T&gt;</c> or <c language="csharp">Task&lt;T&gt;</c>, or the type itself.</summary>
    /// <param name="type">The invocation's type.</param>
    /// <returns>The type the railway is carried in.</returns>
    private static ITypeSymbol? Unwrapped(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Arity: 1 } awaitable
        && (string.Equals(awaitable.Name, "ValueTask", StringComparison.Ordinal)
            || string.Equals(awaitable.Name, "Task", StringComparison.Ordinal))
        && string.Equals(
            awaitable.ContainingNamespace.ToDisplayString(),
            "System.Threading.Tasks",
            StringComparison.Ordinal)
            ? awaitable.TypeArguments[0]
            : type;

    /// <summary>
    /// Whether a member is declared by one of this library's extension classes, such as the async or LINQ
    /// operators. A C# 14 extension block is a type nested in its static class, so the outermost type decides.
    /// </summary>
    /// <param name="type">The type that declares the invoked member.</param>
    /// <returns><see langword="true"/> for a static class in a <c language="csharp">MonadicTypes</c> namespace.</returns>
    private static bool IsLibraryExtension(INamedTypeSymbol type)
    {
        INamedTypeSymbol outermost = type;
        while (outermost.ContainingType is { } containing)
        {
            outermost = containing;
        }

        string ns = outermost.ContainingNamespace.ToDisplayString();
        return outermost.IsStatic
            && (string.Equals(ns, "MonadicTypes", StringComparison.Ordinal)
                || ns.StartsWith("MonadicTypes.", StringComparison.Ordinal));
    }

    private static bool IsMonadicType(INamedTypeSymbol type) =>
        (string.Equals(type.Name, "Result", StringComparison.Ordinal)
            || string.Equals(type.Name, "Option", StringComparison.Ordinal))
        && type.Arity is 1 or 2
        && string.Equals(type.ContainingNamespace.ToDisplayString(), "MonadicTypes", StringComparison.Ordinal);

    private static bool IsMapOwner(INamedTypeSymbol type) =>
        IsMonadicType(type)
        || (string.Equals(type.Name, "ResultCombination", StringComparison.Ordinal)
            && type.Arity == 0
            && string.Equals(type.ContainingNamespace.ToDisplayString(), "MonadicTypes", StringComparison.Ordinal));

    private static bool IsResultType(INamedTypeSymbol type) =>
        string.Equals(type.Name, "Result", StringComparison.Ordinal)
        && type.Arity == 2
        && string.Equals(type.ContainingNamespace.ToDisplayString(), "MonadicTypes", StringComparison.Ordinal);
}
