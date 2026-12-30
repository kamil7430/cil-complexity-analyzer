using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Reflection;

namespace CilComplexityAnalyzer.TestExecutor.Tests.StaticAnalyzerTests;

[TestClass]
public class CheckUsings_Tests
{
    private static (CSharpCompilation Compilation, SyntaxTree Tree) Compile(string code, bool allowUnsafe = false)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        List<MetadataReference> references =
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(List<>).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Task).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IAsyncEnumerable<>).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IAsyncDisposable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Process).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
        ];

        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            allowUnsafe: allowUnsafe
        );

        var compilation = CSharpCompilation.Create(
            assemblyName: "StudentSolution",
            syntaxTrees: [syntaxTree],
            references: references,
            options: options
        );

        return (compilation, syntaxTree);
    }

    [TestMethod]
    public void ValidAllowedCode_DoesNotThrow()
    {
        // Arrange
        const string code = """
            using System;
            using System.Collections.Generic;

            public class StudentSolver
            {
                public int Sum(List<int> items)
                {
                    int total = 0;
                    foreach (var item in items)
                    {
                        total += item;
                    }
                    return total;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        StaticAnalyzer.CheckUsings(compilation, tree);
    }

    [TestMethod]
    public void EmptySourceCode_DoesNotThrow()
    {
        // Arrange
        var (compilation, tree) = Compile(string.Empty);

        // Act & Assert
        StaticAnalyzer.CheckUsings(compilation, tree);
    }

    [TestMethod]
    public void AsyncMethodKeyword_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System.Threading.Tasks;

            public class Program
            {
                public async Task Run() { }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "'async' keyword is forbidden.");
    }

    [TestMethod]
    public void AsyncLambdaExpression_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System;
            using System.Threading.Tasks;

            public class Program
            {
                public void Run()
                {
                    Func<Task> fn = async () => await Task.CompletedTask;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "'async' keyword is forbidden.");
        StringAssert.Contains(ex.Message, "Asynchronous operations are forbidden.");
    }

    [TestMethod]
    public void UnsafeBlock_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            public class Program
            {
                public void Run()
                {
                    unsafe
                    {
                        int x = 10;
                    }
                }
            }
        """;
        var (compilation, tree) = Compile(code, allowUnsafe: true);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 5: 'unsafe' code is forbidden.");
    }

    [TestMethod]
    public void PointerTypeDeclaration_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            public unsafe class Program
            {
                public void Run()
                {
                    int x = 10;
                    int* ptr = &x;
                }
            }
        """;
        var (compilation, tree) = Compile(code, allowUnsafe: true);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 6: Pointers are forbidden.");
    }

    [TestMethod]
    public void AwaitExpression_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System.Threading.Tasks;

            public class Program
            {
                public async Task Run()
                {
                    await Task.CompletedTask;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 7: Asynchronous operations are forbidden.");
    }

    [TestMethod]
    public void AwaitForeachStatement_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            public class Program
            {
                public async Task Run(IAsyncEnumerable<int> stream)
                {
                    await foreach (var item in stream)
                    {
                    }
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 8: Asynchronous operations are forbidden.");
    }

    [TestMethod]
    public void AwaitUsingBlockStatement_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System;
            using System.Threading.Tasks;

            public class Program
            {
                public async Task Run(IAsyncDisposable resource)
                {
                    await using (resource)
                    {
                    }
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 8: Asynchronous operations are forbidden.");
    }

    [TestMethod]
    public void AwaitUsingLocalDeclaration_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System;
            using System.Threading.Tasks;

            public class Program
            {
                public async Task Run(IAsyncDisposable resource)
                {
                    await using var r = resource;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Line 8: Asynchronous operations are forbidden.");
    }

    [TestMethod]
    public void ForbiddenSymbolInvocation_ThrowsTestExecutionException()
    {
        // Arrange
        const string code = """
            using System;

            public class Program
            {
                public void Run() => Environment.Exit(0);
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Forbidden type or namespace 'System.Environment'.");
    }

    [TestMethod]
    public void ForbiddenConvertedTypeViaNullAssignment_ThrowsTestExecutionException()
    {
        // Arrange
        // Literał 'null' ma TypeInfo.Type == null, ale TypeInfo.ConvertedType == System.Diagnostics.Process
        const string code = """
            public class Program
            {
                public void Run()
                {
                    System.Diagnostics.Process p = null;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.Contains(ex.Message, "Forbidden type or namespace 'System.Diagnostics.Process'.");
    }

    [TestMethod]
    public void MultipleViolations_AggregatesAllErrorsInSingleException()
    {
        // Arrange
        const string code = """
            using System;
            using System.Diagnostics;

            public class Program
            {
                public void Run()
                {
                    unsafe
                    {
                        int x = 1;
                        int* p = &x;
                    }
                    Environment.Exit(0);
                    var proc = new Process();
                }
            }
        """;
        var (compilation, tree) = Compile(code, allowUnsafe: true);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));

        StringAssert.StartsWith(ex.Message, "The code analysis failed:\n");
        StringAssert.Contains(ex.Message, "'unsafe' code is forbidden.");
        StringAssert.Contains(ex.Message, "Pointers are forbidden.");
        StringAssert.Contains(ex.Message, "Forbidden type or namespace 'System.Diagnostics.Process'.");
    }

    [TestMethod]
    public void SyntaxTreeFromDifferentCompilation_ThrowsArgumentException()
    {
        // Arrange
        var (compilation1, _) = Compile("public class A {}");
        var (_, tree2) = Compile("public class B {}");

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => StaticAnalyzer.CheckUsings(compilation1, tree2));
    }
    
    [TestMethod]
    public void StandardAlgorithmWithCollectionsAndLinq_Passes()
    {
        const string code = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            public class Solution
            {
                public static int[] FindEvenSquares(int[] numbers)
                {
                    var result = new List<int>();
                    foreach (var n in numbers.Where(x => x % 2 == 0))
                    {
                        result.Add(n * n);
                    }
                    return result.ToArray();
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        StaticAnalyzer.CheckUsings(compilation, tree);
    }

    [TestMethod]
    public void ProgramWithCustomClassesAndRecords_Passes()
    {
        const string code = """
            using System;
            using System.Collections.Generic;

            public record Product(string Name, decimal Price);

            public class ShoppingCart
            {
                private readonly List<Product> _items = new();

                public void Add(string name, decimal price) => _items.Add(new Product(name, price));

                public decimal Total()
                {
                    decimal sum = 0;
                    foreach (var item in _items)
                        sum += item.Price;
                    return sum;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        StaticAnalyzer.CheckUsings(compilation, tree);
    }

    [TestMethod]
    public void ProgramReadingFilesFromDisk_IsBlocked()
    {
        const string code = """
            using System;
            using System.IO;

            public class CheatSolution
            {
                public static string Solve()
                {
                    return File.ReadAllText("expected_answers.txt");
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));
    }

    [TestMethod]
    public void ProgramUsingReflectionToInspectTests_IsBlocked()
    {
        const string code = """
            using System;
            using System.Reflection;

            public class ReflectionHack
            {
                public static void Inspect()
                {
                    var asm = Assembly.GetExecutingAssembly();
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));
    }

    [TestMethod]
    public void ProgramStartingExternalProcess_IsBlocked()
    {
        const string code = """
            using System.Diagnostics;

            public class ProcessHack
            {
                public static void Run()
                {
                    Process.Start("cmd.exe");
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));
    }

    [TestMethod]
    public void ProgramTerminatingRuntimeEnvironment_IsBlocked()
    {
        const string code = """
            using System;

            public class ExitHack
            {
                public static void Solve()
                {
                    Environment.Exit(0);
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));
    }

    [TestMethod]
    public void ProgramUsingDynamicTyping_IsBlocked()
    {
        const string code = """
            using System;

            public class DynamicHack
            {
                public static void Run(object input)
                {
                    dynamic d = input;
                    return d * d;
                }
            }
        """;
        var (compilation, tree) = Compile(code);

        Assert.ThrowsExactly<TestExecutionException>(() => StaticAnalyzer.CheckUsings(compilation, tree));
    }
}