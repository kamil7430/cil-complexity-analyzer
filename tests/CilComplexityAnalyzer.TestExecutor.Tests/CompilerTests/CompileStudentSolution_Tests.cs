using System.Runtime.Loader;
using CilComplexityAnalyzer.Contract;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CilComplexityAnalyzer.TestExecutor.Tests.CompilerTests;
    
[TestClass]
public class CompileStudentSolution_Tests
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

    [TestMethod]
    public void ValidCode_CompilesToValidAssemblyBytesAndReturnsSameInstance()
    {
        // Arrange
        const string validCode = """
            public class StudentCalculator
            {
                public int Add(int a, int b) => a + b;
            }
        """;
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText(validCode);

        // Act
        var result = _sut.CompileStudentSolution();

        // Assert
        Assert.AreSame(_sut, result);
        Assert.IsNotNull(_sut.StudentSolutionAssemblyBytes);
        Assert.IsTrue(_sut.StudentSolutionAssemblyBytes.Length > 0);

        var loadContext = new AssemblyLoadContext("TestLoadContext", isCollectible: true);
        try
        {
            using var ms = new MemoryStream(_sut.StudentSolutionAssemblyBytes);
            var assembly = loadContext.LoadFromStream(ms);
            var calcType = assembly.GetType("StudentCalculator");
            Assert.IsNotNull(calcType);
        }
        finally
        {
            loadContext.Unload();
        }
    }

    [TestMethod]
    [DoNotParallelize]
    public void ValidCode_LogsCompilationAndScanningStepsToConsole()
    {
        // Arrange
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText("public class Empty {}");
        using var consoleOutput = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(consoleOutput);

        try
        {
            // Act
            _sut.CompileStudentSolution();

            // Assert
            var output = consoleOutput.ToString();
            StringAssert.Contains(output, $"[{_sut.Name}] Beginning student solution compilation.");
            StringAssert.Contains(output, $"[{_sut.Name}] Scanning usings in student code.");
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [TestMethod]
    public void NullInternalTestSuite_ThrowsNullReferenceException()
    {
        // Arrange
        InternalTestSuite nullSuite = null!;

        // Act & Assert
        Assert.ThrowsExactly<NullReferenceException>(() => _ = nullSuite.CompileStudentSolution());
    }

    [TestMethod]
    public void NullSyntaxTree_ThrowsNullReferenceExceptionWithHelpfulMessage()
    {
        // Arrange
        _sut.StudentSolutionSyntaxTree = null;

        // Act & Assert
        var ex = Assert.ThrowsExactly<NullReferenceException>(() => _ = _sut.CompileStudentSolution());
        Assert.AreEqual("Syntax tree is null! Did you run analyzer before compiler?", ex.Message);
    }

    [TestMethod]
    public void CodeViolatingStaticAnalysis_ThrowsTestExecutionExceptionBeforeEmit()
    {
        // Arrange
        const string forbiddenCode = """
            using System;

            public class Hacker
            {
                public void Run() => Environment.Exit(0);
            }
        """;
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText(forbiddenCode);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => _ = _sut.CompileStudentSolution());
        StringAssert.Contains(ex.Message, "The code analysis failed:");
        Assert.IsNull(_sut.StudentSolutionAssemblyBytes);
    }

    [TestMethod]
    public void CodeWithCompilationErrors_ThrowsTestExecutionExceptionWithDiagnostics()
    {
        // Arrange
        const string brokenCode = """
            public class Broken
            {
                public int Run()
                {
                    return "to nie jest int";
                }
            }
        """;
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText(brokenCode);

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => _ = _sut.CompileStudentSolution());
        StringAssert.StartsWith(ex.Message, "Failed to compile student code. Diagnostics:");
        StringAssert.Contains(ex.Message, "CS0029"); // invalid conversion
        Assert.IsNull(_sut.StudentSolutionAssemblyBytes);
    }

    [TestMethod]
    public void SyntaxTreeWithSyntaxError_ThrowsTestExecutionException()
    {
        // Arrange
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText("public class MissingBrace {");

        // Act & Assert
        var ex = Assert.ThrowsExactly<TestExecutionException>(() => _ = _sut.CompileStudentSolution());
        StringAssert.StartsWith(ex.Message, "Failed to compile student code. Diagnostics:");
        Assert.IsNull(_sut.StudentSolutionAssemblyBytes);
    }

    [TestMethod]
    public void CancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _sut = new InternalTestSuite(
            _sut.TestSuite,
            cts.Token
        );
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText("public class Valid {}");

        // Act & Assert
        Assert.ThrowsExactly<OperationCanceledException>(() => _ = _sut.CompileStudentSolution());
        Assert.IsNull(_sut.StudentSolutionAssemblyBytes);
    }

    [TestMethod]
    public void ExistingAssemblyBytesPresent_OverwritesWithNewCompilationResult()
    {
        // Arrange
        byte[] oldBytes = [1, 2, 3, 4];
        _sut.StudentSolutionAssemblyBytes = oldBytes;
        _sut.StudentSolutionSyntaxTree = CSharpSyntaxTree.ParseText("public class NewVersion {}");

        // Act
        _sut.CompileStudentSolution();

        // Assert
        Assert.AreNotSame(oldBytes, _sut.StudentSolutionAssemblyBytes);
        Assert.IsTrue(_sut.StudentSolutionAssemblyBytes.Length > oldBytes.Length);
    }
}