using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MonadicTypes.Generators;

/// <summary>Generates allocation-free value-function adapters for attributed static methods.</summary>
/// <example>
/// <code language="csharp">
/// [GenerateValueFunction]
/// public static int GetId(User value) =&gt; value.Id;
/// </code>
/// </example>
[Generator(LanguageNames.CSharp)]
public sealed class ValueFunctionGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "MonadicTypes.GenerateValueFunctionAttribute";

    private static readonly DiagnosticDescriptor InvalidMethod = new(
        "MTGEN001",
        "Method cannot be adapted as a value function",
        "Method '{0}' must be an implemented, non-generic static method with one by-value parameter",
        "MonadicTypes.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidContainingType = new(
        "MTGEN002",
        "Containing type cannot host generated value functions",
        "Type '{0}' must be a non-generic, top-level, static partial class",
        "MonadicTypes.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidGeneratedName = new(
        "MTGEN003",
        "Generated value-function name is invalid",
        "Generated name '{0}' must be a valid C# identifier",
        "MonadicTypes.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DuplicateGeneratedName = new(
        "MTGEN004",
        "Generated value-function name is duplicated",
        "Type '{0}' contains more than one generated value function named '{1}'",
        "MonadicTypes.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>Creates the generator instance used by the Roslyn compiler host.</summary>
    /// <remarks>Application code does not construct the generator; the compiler host discovers it through <see cref="GeneratorAttribute"/>.</remarks>
    /// <example>
    /// <code language="csharp">
    /// [GenerateValueFunction]
    /// public static decimal Total(Order order) =&gt; order.Lines.Sum(static (OrderLine line) =&gt; line.Price);
    /// </code>
    /// </example>
    public ValueFunctionGenerator()
    {
    }

    /// <summary>Registers attribute emission, method discovery, validation, and adapter generation.</summary>
    /// <remarks>The Roslyn compiler host invokes this method. Application code uses the emitted attribute and callable members instead.</remarks>
    /// <param name="context">The incremental generator initialization context.</param>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;decimal, Error&gt; total = order.Map(Orders.Functions.Total);
    /// </code>
    /// </example>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
            output.AddSource("GenerateValueFunctionAttribute.g.cs", SourceText.From(AttributeSource, Encoding.UTF8)));

        IncrementalValuesProvider<MethodCandidate> methods = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeMetadataName,
            static (node, _) => node is MethodDeclarationSyntax,
            static (syntaxContext, cancellationToken) => CreateCandidate(syntaxContext, cancellationToken))
            .WithTrackingName("ValueFunctionCandidates");

        context.RegisterSourceOutput(methods.Collect(), static (output, candidates) => Execute(output, candidates));
    }

    private static MethodCandidate CreateCandidate(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var method = (IMethodSymbol)context.TargetSymbol;
        INamedTypeSymbol containingType = method.ContainingType;
        string generatedName = method.Name;
        AttributeData attribute = context.Attributes[0];
        if (attribute.ConstructorArguments.Length == 1
            && attribute.ConstructorArguments[0].Value is string requestedName)
        {
            generatedName = requestedName;
        }

        bool methodIsValid = method.IsStatic
            && !method.IsGenericMethod
            && method.Parameters.Length == 1
            && method.Parameters[0].RefKind == RefKind.None
            && !method.IsAbstract
            && !method.IsExtern;
        bool isPartial = containingType.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .OfType<TypeDeclarationSyntax>()
            .Any(static declaration => declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
        bool typeIsValid = containingType.IsStatic
            && containingType.TypeParameters.Length == 0
            && containingType.ContainingType is null
            && isPartial;
        Location location = context.TargetNode.GetLocation();

        return new MethodCandidate(
            containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            containingType.Name,
            containingType.ContainingNamespace.IsGlobalNamespace
                ? string.Empty
                : containingType.ContainingNamespace.ToDisplayString(),
            AccessibilityText(containingType.DeclaredAccessibility),
            typeIsValid,
            method.Name,
            AccessibilityText(method.DeclaredAccessibility),
            methodIsValid,
            method.ReturnsVoid,
            methodIsValid ? method.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : string.Empty,
            method.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            methodIsValid ? method.Parameters[0].Name : string.Empty,
            generatedName,
            location.SourceTree?.FilePath ?? string.Empty,
            location.SourceSpan,
            location.GetLineSpan().Span);
    }

    private static void Execute(SourceProductionContext context, ImmutableArray<MethodCandidate> candidates)
    {
        foreach (IGrouping<string, MethodCandidate> typeGroup in candidates.GroupBy(
                     static candidate => candidate.ContainingTypeKey,
                     StringComparer.Ordinal))
        {
            MethodCandidate[] validCandidates =
            [
                .. typeGroup.Where(candidate => Validate(context, candidate)),
            ];

            foreach (IGrouping<string, MethodCandidate> duplicate in validCandidates
                         .GroupBy(static candidate => candidate.GeneratedName, StringComparer.Ordinal)
                         .Where(static group => group.Skip(1).Any()))
            {
                foreach (MethodCandidate candidate in duplicate)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DuplicateGeneratedName,
                        candidate.Location,
                        candidate.ContainingTypeName,
                        duplicate.Key));
                }
            }

            MethodCandidate[] uniqueCandidates =
            [
                .. validCandidates
                    .GroupBy(static candidate => candidate.GeneratedName, StringComparer.Ordinal)
                    .Where(static group => !group.Skip(1).Any())
                    .Select(static group => group.First()),
            ];

            if (uniqueCandidates.Length != 0)
            {
                Emit(context, uniqueCandidates);
            }
        }
    }

    private static bool Validate(SourceProductionContext context, MethodCandidate candidate)
    {
        if (!candidate.MethodIsValid)
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidMethod, candidate.Location, candidate.MethodName));
            return false;
        }

        if (!candidate.TypeIsValid)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                InvalidContainingType,
                candidate.Location,
                candidate.ContainingTypeName));
            return false;
        }

        // IsValidIdentifier accepts reserved keywords such as "class", which would emit uncompilable source
        // instead of this diagnostic; the generated name is written without an @ prefix.
        if (!SyntaxFacts.IsValidIdentifier(candidate.GeneratedName)
            || SyntaxFacts.GetKeywordKind(candidate.GeneratedName) is not SyntaxKind.None)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                InvalidGeneratedName,
                candidate.Location,
                candidate.GeneratedName));
            return false;
        }

        return true;
    }

    private static void Emit(SourceProductionContext context, IReadOnlyList<MethodCandidate> candidates)
    {
        MethodCandidate first = candidates[0];
        string namespaceName = first.NamespaceName;
        string typeAccessibility = first.TypeAccessibility;
        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\n");

        if (namespaceName.Length != 0)
        {
            source.Append("namespace ").Append(namespaceName).Append(";\n\n");
        }

        source.Append(typeAccessibility).Append(" static partial class ")
            .Append(Escape(first.ContainingTypeName)).Append("\n{\n")
            .Append("    /// <summary>Allocation-free callable tokens for the methods of <c>")
            .Append(first.ContainingTypeName)
            .Append("</c> marked with <c>[GenerateValueFunction]</c>.</summary>\n")
            .Append("    ").Append(typeAccessibility).Append(" static partial class Functions\n    {\n");

        foreach (MethodCandidate candidate in candidates)
        {
            AppendProperty(source, candidate);
        }

        source.Append("    }\n\n");

        foreach (MethodCandidate candidate in candidates)
        {
            AppendAdapter(source, candidate);
        }

        source.Append("}\n");
        string hintName = Sanitize(namespaceName + "." + first.ContainingTypeName) + ".ValueFunctions.g.cs";
        context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static void AppendProperty(StringBuilder source, MethodCandidate candidate)
    {
        string adapter = AdapterName(candidate);

        source.Append("        /// <summary>Gets the generated callable token for <c>")
            .Append(candidate.MethodName)
            .Append("</c>.</summary>\n")
            .Append("        /// <example><code>");
        if (!candidate.ReturnsVoid)
        {
            source.Append("var result = ");
        }

        source.Append(Escape(candidate.ContainingTypeName))
            .Append(".Functions.")
            .Append(Escape(candidate.GeneratedName))
            .Append(".Invoke(")
            .Append(Escape(candidate.ParameterName))
            .Append(");</code></example>\n")
            .Append("        ")
            .Append(candidate.MethodAccessibility)
            .Append(" static global::MonadicTypes.");
        if (candidate.ReturnsVoid)
        {
            source.Append("ValueAction<").Append(candidate.InputType).Append(", ").Append(adapter).Append("> ");
        }
        else
        {
            source.Append("ValueFunction<").Append(candidate.InputType).Append(", ").Append(candidate.OutputType)
                .Append(", ").Append(adapter).Append("> ");
        }

        source.Append(Escape(candidate.GeneratedName)).Append(" => default;\n");
    }

    private static void AppendAdapter(StringBuilder source, MethodCandidate candidate)
    {
        string input = candidate.InputType;
        string output = candidate.OutputType;
        string adapter = AdapterName(candidate);
        string method = Escape(candidate.MethodName);

        source.Append("    /// <summary>Forwards the input to <c>")
            .Append(candidate.MethodName)
            .Append("</c> without delegate dispatch.</summary>\n    ")
            .Append(candidate.MethodAccessibility)
            .Append(" readonly struct ")
            .Append(adapter)
            .Append(" : global::MonadicTypes.");
        if (candidate.ReturnsVoid)
        {
            source.Append("IValueAction<").Append(input).Append(">\n")
                .Append("    {\n")
                .Append("        /// <summary>Forwards <paramref name=\"value\"/> to the attributed method.</summary>\n")
                .Append("        /// <param name=\"value\">Input value.</param>\n")
                .Append("        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]\n")
                .Append("        public void Invoke(").Append(input).Append(" value) => ");
        }
        else
        {
            source.Append("IValueFunction<").Append(input).Append(", ").Append(output).Append(">\n")
                .Append("    {\n")
                .Append("        /// <summary>Forwards <paramref name=\"value\"/> to the attributed method.</summary>\n")
                .Append("        /// <param name=\"value\">Input value.</param>\n")
                .Append("        /// <returns>The attributed method's output.</returns>\n")
                .Append("        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]\n")
                .Append("        public ").Append(output).Append(" Invoke(").Append(input).Append(" value) => ");
        }

        source.Append(method).Append("(value);\n")
            .Append("    }\n\n");
    }

    private static string AdapterName(MethodCandidate candidate) =>
        "__" + candidate.GeneratedName + "ValueFunction";

    private static string AccessibilityText(Accessibility accessibility) => accessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Internal => "internal",
        Accessibility.Private => "private",
        Accessibility.NotApplicable
            or Accessibility.ProtectedAndInternal
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal => "internal",
        _ => "internal",
    };

    private static string Escape(string identifier) =>
        SyntaxFacts.GetKeywordKind(identifier) == SyntaxKind.None ? identifier : "@" + identifier;

    private static string Sanitize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (char character in value)
        {
            builder.Append(char.IsLetterOrDigit(character) || character == '_' ? character : '_');
        }

        return builder.ToString();
    }

    [SuppressMessage("Usage", "MA0136:Raw String contains an implicit end of line character", Justification = ".gitattributes checks every source file out with LF endings, so the emitted attribute source is identical on every machine; generated code must be deterministic (docs/coding-style.md section 14).")]
    private const string AttributeSource = """
// <auto-generated/>
#nullable enable
namespace MonadicTypes;

/// <summary>Requests an allocation-free callable wrapper for an eligible static method.</summary>
/// <remarks>The original method remains directly callable. The generated token is exposed through the containing type's <c>Functions</c> class.</remarks>
/// <example><code>[GenerateValueFunction] public static long Widen(int value) =&gt; value;</code></example>
[global::System.Diagnostics.Conditional("MONADIC_TYPES_GENERATOR_ATTRIBUTES")]
[global::System.AttributeUsage(global::System.AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
internal sealed class GenerateValueFunctionAttribute : global::System.Attribute
{
    /// <summary>Uses the attributed method name for the generated callable property.</summary>
    public GenerateValueFunctionAttribute()
    {
    }

    /// <summary>Uses <paramref name="name"/> for the generated callable property.</summary>
    /// <param name="name">Valid C# identifier for the generated property.</param>
    public GenerateValueFunctionAttribute(string name) => Name = name;

    /// <summary>Gets the requested generated property name, or null to use the method name.</summary>
    public string? Name { get; }
}
""";

    /// <summary>
    /// What the output step needs from one attributed method, as values only. The incremental pipeline compares
    /// these between runs; a symbol or a <see cref="Microsoft.CodeAnalysis.Location"/> would make every candidate
    /// look new after any edit and keep the previous compilation alive, so neither is held here.
    /// </summary>
    /// <param name="containingTypeKey">The containing type's fully qualified name, which groups candidates.</param>
    /// <param name="containingTypeName">The containing type's simple name.</param>
    /// <param name="namespaceName">The containing namespace, or empty for the global namespace.</param>
    /// <param name="typeAccessibility">The containing type's accessibility keyword.</param>
    /// <param name="typeIsValid">Whether the containing type is a static, non-generic, top-level partial class.</param>
    /// <param name="methodName">The attributed method's name.</param>
    /// <param name="methodAccessibility">The attributed method's accessibility keyword.</param>
    /// <param name="methodIsValid">Whether the method is static, non-generic and takes one by-value parameter.</param>
    /// <param name="returnsVoid">Whether the method returns nothing.</param>
    /// <param name="inputType">The parameter's fully qualified type, or empty for an invalid method.</param>
    /// <param name="outputType">The return type, fully qualified.</param>
    /// <param name="parameterName">The parameter's name, or empty for an invalid method.</param>
    /// <param name="generatedName">The name the callable token is generated under.</param>
    /// <param name="filePath">The path of the file declaring the method.</param>
    /// <param name="span">The method declaration's span.</param>
    /// <param name="lineSpan">The method declaration's line span.</param>
    private sealed class MethodCandidate(
        string containingTypeKey,
        string containingTypeName,
        string namespaceName,
        string typeAccessibility,
        bool typeIsValid,
        string methodName,
        string methodAccessibility,
        bool methodIsValid,
        bool returnsVoid,
        string inputType,
        string outputType,
        string parameterName,
        string generatedName,
        string filePath,
        TextSpan span,
        LinePositionSpan lineSpan) : IEquatable<MethodCandidate>
    {
        public string ContainingTypeKey { get; } = containingTypeKey;

        public string ContainingTypeName { get; } = containingTypeName;

        public string NamespaceName { get; } = namespaceName;

        public string TypeAccessibility { get; } = typeAccessibility;

        public bool TypeIsValid { get; } = typeIsValid;

        public string MethodName { get; } = methodName;

        public string MethodAccessibility { get; } = methodAccessibility;

        public bool MethodIsValid { get; } = methodIsValid;

        public bool ReturnsVoid { get; } = returnsVoid;

        public string InputType { get; } = inputType;

        public string OutputType { get; } = outputType;

        public string ParameterName { get; } = parameterName;

        public string GeneratedName { get; } = generatedName;

        public Location Location => Location.Create(filePath, span, lineSpan);

        public bool Equals(MethodCandidate? other) =>
            other is not null
            && string.Equals(ContainingTypeKey, other.ContainingTypeKey, StringComparison.Ordinal)
            && string.Equals(ContainingTypeName, other.ContainingTypeName, StringComparison.Ordinal)
            && string.Equals(NamespaceName, other.NamespaceName, StringComparison.Ordinal)
            && string.Equals(TypeAccessibility, other.TypeAccessibility, StringComparison.Ordinal)
            && TypeIsValid == other.TypeIsValid
            && string.Equals(MethodName, other.MethodName, StringComparison.Ordinal)
            && string.Equals(MethodAccessibility, other.MethodAccessibility, StringComparison.Ordinal)
            && MethodIsValid == other.MethodIsValid
            && ReturnsVoid == other.ReturnsVoid
            && string.Equals(InputType, other.InputType, StringComparison.Ordinal)
            && string.Equals(OutputType, other.OutputType, StringComparison.Ordinal)
            && string.Equals(ParameterName, other.ParameterName, StringComparison.Ordinal)
            && string.Equals(GeneratedName, other.GeneratedName, StringComparison.Ordinal)
            && string.Equals(filePath, other.FilePath, StringComparison.Ordinal)
            && span.Equals(other.Span)
            && lineSpan.Equals(other.LineSpan);

        public override bool Equals(object? obj) => Equals(obj as MethodCandidate);

        public override int GetHashCode() =>
            (StringComparer.Ordinal.GetHashCode(ContainingTypeKey) * 31)
            + (StringComparer.Ordinal.GetHashCode(MethodName) * 17)
            + span.GetHashCode();

        private string FilePath => filePath;

        private TextSpan Span => span;

        private LinePositionSpan LineSpan => lineSpan;
    }
}
