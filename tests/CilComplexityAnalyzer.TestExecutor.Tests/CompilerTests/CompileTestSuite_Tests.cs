using System.Reflection;
using System.Runtime.Loader;
using CilComplexityAnalyzer.Contract;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CilComplexityAnalyzer.TestExecutor.Tests.CompilerTests;

[TestClass]
public class CompileTestSuiteTests
{
    private Mock<TestSuite> _testSuiteMock;
    private InternalTestSuite _sut;

    [TestInitialize]
    public void Setup()
    {
        _testSuiteMock = new Mock<TestSuite>();
        _sut = new InternalTestSuite(
            _testSuiteMock.Object,
            CancellationToken.None
        );
    }

    private static byte[] CompileStudentBytes(string code)
    {
        var tree = CSharpSyntaxTree.ParseText(code);
        var compilation = CSharpCompilation.Create(
            assemblyName: "StudentSolution",
            syntaxTrees: [tree],
            references: Basic.Reference.Assemblies.Net100.References.All,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var ms = new MemoryStream();
        var result = compilation.Emit(ms);
        
        return result.Success ? ms.ToArray() : throw new InvalidOperationException("Code compilation failed.");
    }

    [TestMethod]
    public void ValidTestSuite_EmbedsStudentSolutionAsPublicManifestResourceWithExactBytes()
    {
        // Arrange
        var studentBytes = CompileStudentBytes("""
            public class StudentMath
            {
                public static int Square(int x) => x * x;
            }
        """);

        _sut.StudentSolutionAssemblyBytes = studentBytes;
        _sut.TestSuiteSyntaxTree = CSharpSyntaxTree.ParseText("""
            public class SuiteRunner
            {
                public static int Verify() => StudentMath.Square(5);
            }
        """);

        // Act
        _sut.CompileTestSuite();

        // Assert
        Assert.IsNotNull(_sut.TestSuiteAssemblyBytes);

        var loadContext = new AssemblyLoadContext("TestSuiteResourceContext", isCollectible: true);
        try
        {
            using var suiteStream = new MemoryStream(_sut.TestSuiteAssemblyBytes);
            var suiteAssembly = loadContext.LoadFromStream(suiteStream);

            var resourceInfo = suiteAssembly.GetManifestResourceInfo("StudentSolution");
            Assert.IsNotNull(resourceInfo);
            Assert.IsTrue(resourceInfo.ResourceLocation.HasFlag(ResourceLocation.Embedded));

            using var resourceStream = suiteAssembly.GetManifestResourceStream("StudentSolution");
            Assert.IsNotNull(resourceStream);

            using var extractedBytesStream = new MemoryStream();
            resourceStream.CopyTo(extractedBytesStream);
            CollectionAssert.AreEqual(studentBytes, extractedBytesStream.ToArray());
        }
        finally
        {
            loadContext.Unload();
        }
    }

    [TestMethod]
    public void TestSuiteReferencingStudentType_CanResolveAndExecuteStudentCodeAtRuntime()
    {
        // Arrange
        var studentBytes = CompileStudentBytes("""
            public class StudentGreeter
            {
                public string Greet(string name) => $"Hello, {name}!";
            }
        """);

        _sut.StudentSolutionAssemblyBytes = studentBytes;
        _sut.TestSuiteSyntaxTree = CSharpSyntaxTree.ParseText("""
            public class GreeterTests
            {
                public static string RunTest()
                {
                    var greeter = new StudentGreeter();
                    return greeter.Greet("World");
                }
            }
        """);

        // Act
        _sut.CompileTestSuite();

        // Assert
        var loadContext = new AssemblyLoadContext("ExecutionContext", isCollectible: true);
        try
        {
            using var suiteStream = new MemoryStream(_sut.TestSuiteAssemblyBytes!);
            var suiteAssembly = loadContext.LoadFromStream(suiteStream);

            using var embeddedStudentStream = suiteAssembly.GetManifestResourceStream("StudentSolution")!;
            loadContext.LoadFromStream(embeddedStudentStream);

            var testType = suiteAssembly.GetType("GreeterTests")!;
            var runMethod = testType.GetMethod("RunTest")!;
            var output = (string)runMethod.Invoke(null, null)!;

            Assert.AreEqual("Hello, World!", output);
        }
        finally
        {
            loadContext.Unload();
        }
    }
}