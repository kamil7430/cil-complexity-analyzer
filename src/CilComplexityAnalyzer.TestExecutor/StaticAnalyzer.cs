using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CilComplexityAnalyzer.TestExecutor;

internal static class StaticAnalyzer
{
    /// <summary>
    /// Lista dozwolonych w całości przestrzeni nazw.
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
    /// Zbiór typów spoza przestrzeni podanych w `NamespaceWhitelist`, na które chcemy pozwolić.
    /// </summary>
    private static readonly HashSet<string> TypesWhitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.UInt32",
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
    /// Zbiór składowych, które są zabronione nawet wewnątrz dozwolonych typów.
    /// </summary>
    private static readonly HashSet<string> ForbiddenMembers = new(StringComparer.Ordinal)
    {
        "System.Object.GetType",
    };
    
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
    
    private static readonly SymbolDisplayFormat FullClrNameFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.None
    );

    internal static void CheckUsings(CSharpCompilation compilation, SyntaxTree syntaxTree)
    {
        var errors = new List<string>();
        var semanticModel = compilation.GetSemanticModel(syntaxTree);
        var root = syntaxTree.GetRoot();

        if (root.DescendantTokens().Any(t => t.IsKind(SyntaxKind.AsyncKeyword)))
        {
            errors.Add($"Line {GetLine(root)}: 'async' keyword is forbidden.");
        }
        
        foreach (var node in root.DescendantNodes())
        {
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

    internal static void CheckSymbol(ISymbol symbol, SyntaxNode node, IAssemblySymbol userAssembly, List<string> errors)
    {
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
    
    private static int GetLine(SyntaxNode node) =>
        node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
}