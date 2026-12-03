using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace MonadicTypes.TestAnalyzers;

/// <summary>Requires a test that builds a host or test server to dispose it asynchronously.</summary>
/// <remarks>
/// A host owns background services and a server whose shutdown is asynchronous; a synchronous
/// <c>Dispose</c> blocks on it, and a host never disposed leaks its listeners into the next test. The rule
/// is syntactic on purpose: a declaration either carries <c>await using</c> or it does not, while the
/// compiled form cannot say which object a <c>Dispose</c> call releases.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HostDisposalAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The diagnostic identifier for a host that is not disposed asynchronously.</summary>
    public const string DiagnosticId = "MTT0001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Dispose a host with await using",
        "'{0}' holds a {1}; declare it with 'await using' so its shutdown is awaited",
        "MonadicTypes.Tests",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A host or test server built in a test must be declared with await using.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLocalDeclaration, SyntaxKind.LocalDeclarationStatement);
        context.RegisterSyntaxNodeAction(AnalyzeUsingStatement, SyntaxKind.UsingStatement);
    }

    private static void AnalyzeLocalDeclaration(SyntaxNodeAnalysisContext context)
    {
        var statement = (LocalDeclarationStatementSyntax)context.Node;
        bool awaited = statement.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
            && statement.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword);
        if (!awaited)
        {
            Report(context, statement.Declaration);
        }
    }

    private static void AnalyzeUsingStatement(SyntaxNodeAnalysisContext context)
    {
        var statement = (UsingStatementSyntax)context.Node;
        if (statement.Declaration is { } declaration && !statement.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword))
        {
            Report(context, declaration);
        }
    }

    private static void Report(SyntaxNodeAnalysisContext context, VariableDeclarationSyntax declaration)
    {
        foreach (VariableDeclaratorSyntax variable in declaration.Variables)
        {
            if (context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken) is ILocalSymbol local
                && HostKind(local.Type) is { } kind)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, variable.Identifier.GetLocation(), local.Name, kind));
            }
        }
    }

    private static string? HostKind(ITypeSymbol type) =>
        IsNamed(type, "Microsoft.AspNetCore.TestHost", "TestServer") ? "test server"
        : IsNamed(type, "Microsoft.Extensions.Hosting", "IHost") || ImplementsHost(type) ? "host"
        : null;

    private static bool ImplementsHost(ITypeSymbol type)
    {
        foreach (INamedTypeSymbol contract in type.AllInterfaces)
        {
            if (IsNamed(contract, "Microsoft.Extensions.Hosting", "IHost"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNamed(ITypeSymbol type, string containingNamespace, string name) =>
        string.Equals(type.Name, name, StringComparison.Ordinal)
        && string.Equals(type.ContainingNamespace?.ToDisplayString(), containingNamespace, StringComparison.Ordinal);
}
