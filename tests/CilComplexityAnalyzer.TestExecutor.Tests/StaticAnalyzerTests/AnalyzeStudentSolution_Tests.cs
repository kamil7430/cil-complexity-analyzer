using CilComplexityAnalyzer.Contract;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CilComplexityAnalyzer.TestExecutor.Tests.StaticAnalyzerTests;

[TestClass]
public class AnalyzeStudentSolution_Tests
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
    public void ValidCSharpCode_ParsesAndAssignsSyntaxTree()
    {
        // Arrange
        const string validCode = """
            namespace StudentApp
            {
                public class Program
                {
                    public static void Main() => System.Console.WriteLine("Hello");
                }
            }
        """;
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns(validCode);

        // Act
        var result = _sut.AnalyzeStudentSolution();

        // Assert
        Assert.IsNotNull(_sut.StudentSolutionSyntaxTree);
        Assert.AreEqual(validCode, _sut.StudentSolutionSyntaxTree.ToString());
        Assert.IsFalse(
            _sut.StudentSolutionSyntaxTree.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error)
        );
    }

    [TestMethod]
    public void ValidInput_ReturnsSameInstanceForFluentChaining()
    {
        // Arrange
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns("class C {}");

        // Act
        var result = _sut.AnalyzeStudentSolution();

        // Assert
        Assert.AreSame(_sut, result);
    }

    [TestMethod]
    [DoNotParallelize]
    public void LogsStartMessageWithSuiteNameToConsole()
    {
        // Arrange
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns("class C {}");
        using var consoleOutput = new StringWriter();
        var originalOut = Console.Out;
        Console.SetOut(consoleOutput);

        try
        {
            // Act
            _sut.AnalyzeStudentSolution();

            // Assert
            var expectedLog = $"[{_sut.Name}] Beginning student solution static analysis.";
            StringAssert.Contains(consoleOutput.ToString(), expectedLog);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   \n\t  ")]
    public void EmptyOrWhitespaceCode_AssignsEmptySyntaxTreeWithoutErrors(string emptyCode)
    {
        // Arrange
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns(emptyCode);

        // Act
        _sut.AnalyzeStudentSolution();

        // Assert
        Assert.IsNotNull(_sut.StudentSolutionSyntaxTree);
        Assert.AreEqual(0, _sut.StudentSolutionSyntaxTree.GetRoot().ChildNodes().Count());
        Assert.IsFalse(_sut.StudentSolutionSyntaxTree.GetDiagnostics().Any());
    }

    [TestMethod]
    public void CodeWithSyntaxErrors_AssignsSyntaxTreeContainingDiagnostics()
    {
        // Arrange
        const string brokenCode = "public class Broken { int x = ; }";
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns(brokenCode);

        // Act
        _sut.AnalyzeStudentSolution();

        // Assert
        Assert.IsNotNull(_sut.StudentSolutionSyntaxTree);
        Assert.IsTrue(_sut.StudentSolutionSyntaxTree.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error));
    }

    [TestMethod]
    public void ModernCSharpSyntaxAndUnicode_ParsesCorrectly()
    {
        // Arrange
        const string modernCode = """
            // Komentarz z polskimi znakami: ąćęłńóśźż 🚀
            var osoba = new Osoba("Jan", 25);
            record Osoba(string Imie, int Wiek);
        """;
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns(modernCode);

        // Act
        _sut.AnalyzeStudentSolution();

        // Assert
        Assert.IsNotNull(_sut.StudentSolutionSyntaxTree);
        Assert.IsFalse(_sut.StudentSolutionSyntaxTree.GetDiagnostics()
            .Any(d => d.Severity == DiagnosticSeverity.Error)
        );
        Assert.AreEqual(modernCode, _sut.StudentSolutionSyntaxTree.ToString());
    }

    [TestMethod]
    public void ExistingSyntaxTreePresent_OverwritesPreviousTree()
    {
        // Arrange
        var oldTree = CSharpSyntaxTree.ParseText("class Old {}");
        _sut.StudentSolutionSyntaxTree = oldTree;

        const string newCode = "class New {}";
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns(newCode);

        // Act
        _sut.AnalyzeStudentSolution();

        // Assert
        Assert.AreNotSame(oldTree, _sut.StudentSolutionSyntaxTree);
        Assert.AreEqual(newCode, _sut.StudentSolutionSyntaxTree.ToString());
    }

    [TestMethod]
    public void NullInternalTestSuite_ThrowsNullReferenceException()
    {
        // Arrange
        InternalTestSuite nullSuite = null!;

        // Act & Assert
        Assert.ThrowsExactly<NullReferenceException>(() => _ = nullSuite.AnalyzeStudentSolution());
    }

    [TestMethod]
    public void NullTestSuiteProperty_ThrowsNullReferenceException()
    {
        // Arrange
        _sut = new InternalTestSuite(
            null!,
            _sut.CancellationToken
        );

        // Act & Assert
        Assert.ThrowsExactly<NullReferenceException>(() => _ = _sut.AnalyzeStudentSolution());
    }

    [TestMethod]
    public void SourceCodeReturnsNull_ThrowsArgumentNullException()
    {
        // Arrange
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns((string)null!);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => _ = _sut.AnalyzeStudentSolution());
    }

    [TestMethod]
    public void SourceCodeThrowsException_PropagatesExceptionAndLeavesTreeNull()
    {
        // Arrange
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode())
            .Throws(new FileNotFoundException("Not found."));

        // Act & Assert
        Assert.ThrowsExactly<FileNotFoundException>(() => _ = _sut.AnalyzeStudentSolution());
        Assert.IsNull(_sut.StudentSolutionSyntaxTree);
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
        _testSuiteMock.Setup(x => x.StudentSolutionSourceCode()).Returns("public class Test { void M() {} }");

        // Act & Assert
        Assert.ThrowsExactly<OperationCanceledException>(() => _ = _sut.AnalyzeStudentSolution());
        Assert.IsNull(_sut.StudentSolutionSyntaxTree);
    }
}