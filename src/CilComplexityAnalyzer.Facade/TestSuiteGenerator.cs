using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CilComplexityAnalyzer.Facade;

/// <summary>
/// Roslyn incremental source generator that discovers test suites and generates partial boilerplate
/// implementing settings, embedded source code strings, and MSTest wrapper classes.
/// </summary>
[Generator]
public class TestSuiteGenerator : IIncrementalGenerator
{
    private const string TestSuiteBaseFullName = "CilComplexityAnalyzer.Contract.TestSuite";
    private const string TestCaseBaseFullName = "CilComplexityAnalyzer.Contract.TestCase";

    private const string TestSuiteAttributeName = "TestSuiteAttribute";
    private const string ContainerizedAttributeName = "ContainerizedAttribute";
    private const string StudentSolutionAttributeName = "StudentSolutionAttribute";
    
    private const string TestCaseAttributeName = "TestCaseAttribute";
    private const string InstructionCapAttributeName = "InstructionCapAttribute";
    private const string TimeoutMsAttributeName = "TimeoutMsAttribute";
    private const string MemoryMbAttributeName = "MemoryMbAttribute";

    /// <summary>
    /// Configures the incremental generator pipeline to filter class declarations and trigger code emission.
    /// </summary>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var suites = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax, 
                transform: static (ctx, _) => GetSuiteOrNull(ctx))
            .Where(static suite => suite is not null)
            .Select(static (suite, _) => suite!)
            .Collect();

        context.RegisterSourceOutput(suites, Generate);
    }

    /// <summary>
    /// Validates whether a class declaration is a valid top-level TestSuite and extracts its metadata and source code.
    /// </summary>
    private static SuiteInfo? GetSuiteOrNull(GeneratorSyntaxContext ctx)
    {
        var classDecl = (ClassDeclarationSyntax)ctx.Node;

        if (ctx.SemanticModel.GetDeclaredSymbol(classDecl) is not { } suiteSymbol)
            return null;

        // Only public, top-level, concrete classes inheriting from TestSuite and marked with [TestSuite] are processed.
        if (suiteSymbol.DeclaredAccessibility != Accessibility.Public)
            return null;

        if (suiteSymbol.ContainingType is not null)
            return null;

        if (suiteSymbol.IsAbstract || !InheritsFrom(suiteSymbol, TestSuiteBaseFullName) || !suiteSymbol.GetAttributes()
                .Any(a => a.AttributeClass?.Name is TestSuiteAttributeName))
            return null;

        var testSuiteSource = classDecl.SyntaxTree.ToString();

        var studentAttr = suiteSymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name is StudentSolutionAttributeName);

        var containerized = (bool?)suiteSymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name is ContainerizedAttributeName)?
            .ConstructorArguments[0].Value;

        // Extract the full source text of the referenced student solution file via its declaring syntax tree.
        var studentSourceCode = string.Empty;

        if (studentAttr is not null && studentAttr.ConstructorArguments.Length > 0)
        {
            if (studentAttr.ConstructorArguments[0].Value is INamedTypeSymbol studentTypeSymbol)
            {
                var syntaxReference = studentTypeSymbol.DeclaringSyntaxReferences.FirstOrDefault();
                if (syntaxReference is not null)
                {
                    studentSourceCode = syntaxReference.SyntaxTree.ToString();
                }
            }
        }

        // Gather all nested [TestCase] classes inheriting from TestCase along with their constraint attributes.
        var cases = suiteSymbol.GetTypeMembers()
            .Where(m => m.GetAttributes().Any(a => a.AttributeClass?.Name is TestCaseAttributeName)
                && InheritsFrom(m, TestCaseBaseFullName))
            .Select(m => new CaseInfo(
                m.Name,
                (long)m.GetAttributes().First(a => a.AttributeClass?.Name is InstructionCapAttributeName).ConstructorArguments[0].Value!,
                (long)m.GetAttributes().First(a => a.AttributeClass?.Name is TimeoutMsAttributeName).ConstructorArguments[0].Value!,
                (long)m.GetAttributes().First(a => a.AttributeClass?.Name is MemoryMbAttributeName).ConstructorArguments[0].Value!
            ))
            .ToImmutableArray();

        var ns = suiteSymbol.ContainingNamespace.IsGlobalNamespace 
            ? string.Empty : suiteSymbol.ContainingNamespace.ToDisplayString();

        var fullClassName = string.IsNullOrEmpty(ns)
            ? suiteSymbol.Name
            : $"{ns}.{suiteSymbol.Name}";

        return new SuiteInfo(
            Namespace: ns,
            ClassName: suiteSymbol.Name,
            FullClassName: fullClassName,
            TestSuiteSource: testSuiteSource,
            StudentSolutionSource: studentSourceCode,
            Containerized: containerized!.Value,
            Cases: cases
        );
    }

    /// <summary>
    /// Walks the inheritance chain to check whether a symbol derives from the specified base type.
    /// </summary>
    private static bool InheritsFrom(INamedTypeSymbol? symbol, string fullyQualifiedBaseName)
    {
        for (var baseType = symbol?.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.ToDisplayString() == fullyQualifiedBaseName)
                return true;
        }
        return false;
    }
    
    /// <summary>
    /// Emits a `.g.cs` file per suite containing partial implementations of Settings/TestNumber,
    /// embedded source code raw strings, and an MSTest runner wrapper class.
    /// </summary>
    private static void Generate(SourceProductionContext spc, ImmutableArray<SuiteInfo> suites)
    {
        foreach (var suite in suites)
        {
            // Build partial class overrides for suite and test case settings/ordering.
            var eb = new StringBuilder();
            var testNumber = 0;
            eb.AppendLine($"public partial class {suite.ClassName}");
            eb.AppendLine("{");
            eb.AppendLine("    public override TestSuiteSettings Settings()");
            eb.AppendLine("        => new TestSuiteSettings(");
            eb.AppendLine($"            {suite.Containerized.ToString().ToLower()}");
            eb.AppendLine("        );");
            foreach (var @case in suite.Cases)
            {
                eb.AppendLine();
                eb.AppendLine($"    public partial class {@case.Name}");
                eb.AppendLine("    {");
                eb.AppendLine($"        public override int TestNumber() => {testNumber++};");
                eb.AppendLine();
                eb.AppendLine("        public override TestCaseSettings Settings()");
                eb.AppendLine("            => new TestCaseSettings(");
                eb.AppendLine($"                {@case.InstructionCap},");
                eb.AppendLine($"                {@case.TimeoutMs},");
                eb.AppendLine($"                {@case.MemoryMb}");
                eb.AppendLine("            );");
                eb.AppendLine("    }");
            }
            eb.Append("}");
            var extensions = eb.ToString();
            
            // Compose the full generated source file.
            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable enable");
            sb.AppendLine("using CilComplexityAnalyzer.Contract;");
            sb.AppendLine("using Microsoft.VisualStudio.TestTools.UnitTesting;");
            sb.AppendLine("using System.Threading.Tasks;");
            sb.AppendLine();

            if (!string.IsNullOrEmpty(suite.Namespace) && suite.Namespace != "<global namespace>")
            {
                sb.AppendLine($"namespace {suite.Namespace};");
                sb.AppendLine();
            }

            // Embed both student and test suite source code (including generated extensions) as raw string literals.
            sb.AppendLine($"public partial class {suite.ClassName}");
            sb.AppendLine("{");
            sb.AppendLine("    public override string StudentSolutionSourceCode() => \"\"\"");
            sb.AppendLine(suite.StudentSolutionSource);
            sb.AppendLine("\"\"\";");
            sb.AppendLine();
            sb.AppendLine("    public override string TestSuiteSourceCode() => \"\"\"");
            sb.AppendLine(suite.TestSuiteSource);
            sb.AppendLine();
            sb.AppendLine(extensions);
            sb.AppendLine("\"\"\";");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine(extensions);
            sb.AppendLine();
            
            // Generate the MSTest wrapper class delegating execution to TestExecutor.
            sb.AppendLine("[TestClass]");
            sb.AppendLine($"public partial class {suite.ClassName}_Tests");
            sb.AppendLine("{");
            sb.AppendLine($"    private static {suite.FullClassName} _suite = new {suite.FullClassName}();");
            sb.AppendLine("    private static global::CilComplexityAnalyzer.TestExecutor.TestExecutor _executor = null!;");
            sb.AppendLine();
            sb.AppendLine("    [ClassInitialize]");
            sb.AppendLine("    public static void ClassInitialize(TestContext testContext)");
            sb.AppendLine("    {");
            sb.AppendLine("        _executor = new global::CilComplexityAnalyzer.TestExecutor.TestExecutor(_suite, testContext.CancellationToken);");
            sb.AppendLine("    }");
            
            for (int i = 0; i < suite.Cases.Length; i++)
            {
                var testCase = suite.Cases[i];
                sb.AppendLine();
                sb.AppendLine("    [TestMethod]");
                sb.AppendLine($"    public async Task {testCase.Name}()");
                sb.AppendLine("    {");
                sb.AppendLine("          _executor.BeginExecution();");
                sb.AppendLine($"         var result = await _executor.GetResult({i});");
                sb.AppendLine($"         if (!result.Success)");
                sb.AppendLine("         {");
                sb.AppendLine("             Assert.Fail(result.Message ?? \"Test failed without message.\");");
                sb.AppendLine("         }");
                sb.AppendLine("    }");
            }

            sb.AppendLine("}");

            spc.AddSource($"{suite.ClassName}.g.cs", sb.ToString());
        }
    }

    /// <summary>
    /// Immutable metadata model for a discovered test suite.
    /// </summary>
    private sealed record SuiteInfo(
        string Namespace,
        string ClassName,
        string FullClassName,
        string TestSuiteSource,
        string StudentSolutionSource,
        bool Containerized,
        ImmutableArray<CaseInfo> Cases
    );

    /// <summary>
    /// Immutable metadata model for a discovered nested test case.
    /// </summary>
    private sealed record CaseInfo(
        string Name,
        long InstructionCap,
        long TimeoutMs,
        long MemoryMb
    );
}