using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Performs static analysis on student solutions and test suites using Roslyn syntax trees
/// and semantic models to enforce allowed namespaces, types, members, and language features.
/// </summary>
internal static class StaticAnalyzer
{
    /// <summary>
    /// Set of namespaces whose members are fully allowed.
    /// </summary>
    private static readonly HashSet<string> NamespaceWhitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        "ASD",
        "ASD.Graphs",
        "System.Collections.Generic",
        "System.Linq",
        "System.Text",
    };

    /// <summary>
    /// Set of explicitly allowed types outside of <see cref="NamespaceWhitelist"/>.
    /// </summary>
    private static readonly HashSet<string> TypesWhitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.Func<T1, T2, TResult>",
        "System.Nullable<T>",
        "(T1, T2)",
        "System.ValueTuple<T1, T2>",
        "(T1, T2, T3)",
        "System.ValueTuple<T1, T2, T3>",
        "System.Int64",
        "System.Collections.IEnumerable",
        "System.Array",
        "System.Void",
        "System.Object",
        "System.String",
        "System.Int32",
        "System.Double",
        "System.Boolean",
        "System.Decimal",
        "System.DateTime",
        "System.TimeSpan",
        "System.Math",
        "System.Exception",
        "System.ArgumentException",
        "System.InvalidOperationException",
    };
    
    /// <summary>
    /// Set of specific members that are forbidden even inside whitelisted types.
    /// </summary>
    private static readonly HashSet<string> ForbiddenMembers = new(StringComparer.Ordinal)
    {
        "System.Object.GetType",
    };
    
    /// <summary>
    /// Parses the student solution source code into a Roslyn syntax tree.
    /// </summary>
    internal static InternalTestSuite AnalyzeStudentSolution(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning student solution static analysis.");

        var studentSolutionSyntaxTree = CSharpSyntaxTree.ParseText(
            text: internalTestSuite.TestSuite.StudentSolutionSourceCode(),
            cancellationToken: internalTestSuite.CancellationToken
        );
        internalTestSuite.StudentSolutionSyntaxTree = studentSolutionSyntaxTree;
        
        return internalTestSuite;
    }
    
    /// <summary>
    /// Parses the test suite source code into a Roslyn syntax tree.
    /// </summary>
    internal static InternalTestSuite AnalyzeTestSuite(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning test suite static analysis.");

        var testSuiteSyntaxTree = CSharpSyntaxTree.ParseText(
            text: internalTestSuite.TestSuite.TestSuiteSourceCode(),
            cancellationToken: internalTestSuite.CancellationToken
        );
        internalTestSuite.TestSuiteSyntaxTree = testSuiteSyntaxTree;
        
        return internalTestSuite;
    }
    
    // Format used to produce consistent fully-qualified CLR names (e.g., System.Nullable<T>) for whitelist lookup.
    private static readonly SymbolDisplayFormat FullClrNameFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.None
    );

    /// <summary>
    /// Walks the syntax tree and semantic model to reject forbidden keywords (unsafe, pointers, async/await)
    /// and any referenced symbols outside the allowed whitelists.
    /// </summary>
    internal static void CheckUsings(CSharpCompilation compilation, SyntaxTree syntaxTree)
    {
        var errors = new List<string>();
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = syntaxTree.GetRoot();

        // Reject any use of the 'async' keyword across the entire file.
        if (root.DescendantTokens().Any(t => t.IsKind(SyntaxKind.AsyncKeyword)))
        {
            errors.Add($"Line {GetLine(root)}: 'async' keyword is forbidden.");
        }
        
        foreach (var node in root.DescendantNodes())
        {
            // Block unsafe constructs, pointers, and async/await syntax nodes.
            switch (node)
            {
                case UnsafeStatementSyntax:
                    errors.Add($"Line {GetLine(node)}: 'unsafe' code is forbidden.");
                    continue;
                case PointerTypeSyntax:
                    errors.Add($"Line {GetLine(node)}: Pointers are forbidden.");
                    continue;
                case AwaitExpressionSyntax:
                case CommonForEachStatementSyntax { AwaitKeyword.RawKind: not 0 }:
                case UsingStatementSyntax { AwaitKeyword.RawKind: not 0 }:
                case LocalDeclarationStatementSyntax { AwaitKeyword.RawKind: not 0 }:
                    errors.Add($"Line {GetLine(node)}: Asynchronous operations are forbidden.");
                    continue;
            }

            // Validate the resolved symbol, its expression type, and any implicit conversion target type.
            var symbol = semanticModel.GetSymbolInfo(node).Symbol;
            if (symbol != null)
            {
                CheckSymbol(symbol, node, compilation.Assembly, errors);
            }

            var typeInfo = semanticModel.GetTypeInfo(node);
            if (typeInfo.Type != null)
            {
                CheckSymbol(typeInfo.Type, node, compilation.Assembly, errors);
            }

            if (typeInfo.ConvertedType != null &&
                !SymbolEqualityComparer.Default.Equals(typeInfo.Type, typeInfo.ConvertedType))
            {
                CheckSymbol(typeInfo.ConvertedType, node, compilation.Assembly, errors);
            }
        }

        if (errors.Count > 0)
        {
            var errorMessage = string.Join(Environment.NewLine, errors.Distinct());
            throw new TestExecutionException($"The code analysis failed:\n{errorMessage}");
        }
    }

    /// <summary>
    /// Recursively checks whether a symbol and its type arguments are permitted based on
    /// forbidden members, type whitelists, and namespace whitelists.
    /// </summary>
    internal static void CheckSymbol(ISymbol symbol, SyntaxNode node, IAssemblySymbol userAssembly, List<string> errors)
    {
        // Always allow symbols defined within the student's own assembly.
        if (SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, userAssembly))
            return;
        
        switch (symbol)
        {
            case INamespaceSymbol:
                return;
            case IDynamicTypeSymbol:
                errors.Add($"Line {GetLine(node)}: 'dynamic' type is forbidden.");
                return;
            case IArrayTypeSymbol arrayType:
                CheckSymbol(arrayType.ElementType, node, userAssembly, errors);
                return;
        }

        var targetType = symbol as ITypeSymbol ?? symbol.ContainingType;
        if (targetType == null)
            return;
        
        // Recursively validate generic type arguments before checking the open generic definition.
        if (targetType is INamedTypeSymbol namedType)
        {
            foreach (var typeArg in namedType.TypeArguments)
            {
                CheckSymbol(typeArg, node, userAssembly, errors);
            }
            targetType = namedType.OriginalDefinition;
        }
        
        var fullMemberName = $"{targetType.ToDisplayString(FullClrNameFormat)}.{symbol.Name}";
        if (ForbiddenMembers.Contains(fullMemberName))
        {
            errors.Add($"Line {GetLine(node)}: Call '{fullMemberName}' is forbidden.");
            return;
        }

        var fullTypeName = targetType.ToDisplayString(FullClrNameFormat);
        if (TypesWhitelist.Contains(fullTypeName) || NamespaceWhitelist.Contains(fullTypeName))
            return;

        if (targetType.ContainingNamespace?.IsGlobalNamespace ?? false) 
            return;
        
        var ns = targetType.ContainingNamespace?.ToDisplayString();
        if (ns != null && NamespaceWhitelist.Contains(ns))
            return;
            
        errors.Add($"Line {GetLine(node)}: Forbidden type or namespace '{fullTypeName}'.");
    }
    
    /// <summary>
    /// Returns the 1-based line number where the syntax node starts.
    /// </summary>
    private static int GetLine(SyntaxNode node) =>
        node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
}