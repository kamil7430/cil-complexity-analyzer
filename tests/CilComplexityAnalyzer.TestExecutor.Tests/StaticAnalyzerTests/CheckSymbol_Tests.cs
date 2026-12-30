using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Reflection;

namespace CilComplexityAnalyzer.TestExecutor.Tests.StaticAnalyzerTests;

[TestClass]
public class CheckSymbol_Tests
{
    private static (CSharpCompilation Compilation, SemanticModel Model, SyntaxNode Root) Compile(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        List<MetadataReference> references =
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(List<>).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Process).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
            MetadataReference.CreateFromFile(Assembly.Load("Microsoft.CSharp").Location),
        ];

        var compilation = CSharpCompilation.Create(
            assemblyName: "StudentSolution",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        return (compilation, compilation.GetSemanticModel(syntaxTree), syntaxTree.GetRoot());
    }
    
    private static List<string> InvokeCheckSymbol(ISymbol symbol, SyntaxNode node, IAssemblySymbol userAssembly)
    {
        var errors = new List<string>();
        StaticAnalyzer.CheckSymbol(symbol, node, userAssembly, errors);
        return errors;
    }

    [TestMethod]
    public void SymbolFromUserAssembly_AddsNoErrors()
    {
        // Arrange
        const string code = """
            public class StudentHelper { }
            public class Program { StudentHelper _h; }
        """;
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var symbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(symbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void NamespaceSymbol_AddsNoErrors()
    {
        // Arrange
        const string code = "using System.Diagnostics;";
        var (compilation, model, root) = Compile(code);
        var usingNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.UsingDirectiveSyntax>()
            .First();
        var nsSymbol = model.GetSymbolInfo(usingNode.Name!).Symbol!; // INamespaceSymbol

        // Act
        var errors = InvokeCheckSymbol(nsSymbol, usingNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void DynamicType_AddsDynamicForbiddenErrorWithCorrectLine()
    {
        // Arrange
        const string code = """
            public class Program
            {
                // linia 3
                dynamic _x;
            }
        """;
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var dynamicSymbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(dynamicSymbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(1, errors.Count);
        Assert.AreEqual("Line 4: 'dynamic' type is forbidden.", errors[0]);
    }

    [TestMethod]
    public void ArrayOfAllowedType_AddsNoErrors()
    {
        // Arrange
        const string code = "public class Program { int[] _numbers; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var arraySymbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(arraySymbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void NestedArrayOfForbiddenType_ChecksElementTypeRecursively()
    {
        // Arrange
        const string code = "public class Program { System.Diagnostics.Process[][] _processes; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var arraySymbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(arraySymbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0], "Forbidden type or namespace 'System.Diagnostics.Process'");
    }

    [TestMethod]
    public void AssemblySymbolWithoutContainingType_ReturnsSafelyWithoutErrors()
    {
        // Arrange
        var (compilation, _, root) = Compile("public class Program {}");
        var mscorlibAssemblySymbol = compilation.References
            .Select(r => compilation.GetAssemblyOrModuleSymbol(r))
            .OfType<IAssemblySymbol>()
            .First();

        // Act
        var errors = InvokeCheckSymbol(mscorlibAssemblySymbol, root, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void GenericTypeWithAllowedDefinitionAndAllowedArgument_AddsNoErrors()
    {
        // Arrange
        const string code = "public class Program { System.Collections.Generic.List<int> _list; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var listSymbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(listSymbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void GenericTypeWithForbiddenTypeArgument_ReportsForbiddenArgument()
    {
        // Arrange
        const string code =
            "public class Program { System.Collections.Generic.List<System.Diagnostics.Process> _list; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var listSymbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(listSymbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0], "System.Diagnostics.Process");
    }

    [TestMethod]
    public void ForbiddenMemberInWhitelistedNamespace_ReportsForbiddenCall()
    {
        const string code = """
            public class Program
            {
                private object _object = new();
            
                public void Run() => _object.GetType();
            }
        """;
        var (compilation, model, root) = Compile(code);
        var invocationNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax>()
            .First();
        var methodSymbol = model.GetSymbolInfo(invocationNode).Symbol!;

        // Act
        var errors = InvokeCheckSymbol(methodSymbol, invocationNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(1, errors.Count);
        Assert.AreEqual("Line 5: Call 'System.Object.GetType' is forbidden.", errors[0]);
    }

    [TestMethod]
    public void TypeInTypesWhitelist_AddsNoErrorsEvenIfNamespaceIsNotWhitelisted()
    {
        const string code = "public class Program { private ArgumentException _ex; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var symbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(symbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    public void TypeNotInAnyWhitelist_ReportsForbiddenTypeOrNamespace()
    {
        // Arrange
        const string code = "public class Program { System.Diagnostics.Process _proc; }";
        var (compilation, model, root) = Compile(code);
        var fieldNode = root.DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax>()
            .First();
        var symbol = model.GetTypeInfo(fieldNode.Declaration.Type).Type!;

        // Act
        var errors = InvokeCheckSymbol(symbol, fieldNode, compilation.Assembly);

        // Assert
        Assert.AreEqual(1, errors.Count);
        Assert.AreEqual("Line 1: Forbidden type or namespace 'System.Diagnostics.Process'.", errors[0]);
    }
}