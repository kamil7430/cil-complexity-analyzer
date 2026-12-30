using System.Reflection;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using Microsoft.CodeAnalysis;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Holds runtime state and intermediate pipeline artifacts (syntax trees, compiled bytes)
/// for a single test suite execution.
/// </summary>
internal class InternalTestSuite(TestSuite testSuite, CancellationToken cancellationToken)
{
    /// <summary>
    /// The underlying test suite instance being analyzed and executed.
    /// </summary>
    internal TestSuite TestSuite { get; } = testSuite;

    /// <summary>
    /// Token used to cancel parsing, compilation, or execution steps.
    /// </summary>
    internal CancellationToken CancellationToken { get; } = cancellationToken;
    
    /// <summary>
    /// Fully qualified type name of the test suite, used for logging and assembly naming.
    /// </summary>
    internal string Name 
        => TestSuite.GetType().ToString();
    
    /// <summary>
    /// Lazily discovers, instantiates, and orders all nested [TestCase] classes by <see cref="TestCase.TestNumber"/>.
    /// </summary>
    internal Lazy<TestCase[]> TestCases { get; } = new(() => testSuite.GetType()
        .GetNestedTypes()
        .Where(t => t.GetCustomAttribute<TestCaseAttribute>() is not null)
        .Select(t => (TestCase)Activator.CreateInstance(t)!)
        .OrderBy(o => o.TestNumber())
        .ToArray()
    );
    
    /// <summary>
    /// Parsed Roslyn syntax tree of the student's solution source code.
    /// </summary>
    internal SyntaxTree? StudentSolutionSyntaxTree { get; set; }
    
    /// <summary>
    /// Compiled student solution assembly bytes.
    /// </summary>
    internal byte[]? StudentSolutionAssemblyBytes { get; set; }
    
    /// <summary>
    /// Parsed Roslyn syntax tree of the test suite source code.
    /// </summary>
    internal SyntaxTree? TestSuiteSyntaxTree { get; set; }
    
    /// <summary>
    /// Compiled test suite assembly bytes containing the embedded student solution resource.
    /// </summary>
    internal byte[]? TestSuiteAssemblyBytes { get; set; }
}