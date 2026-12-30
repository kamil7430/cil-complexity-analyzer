namespace CilComplexityAnalyzer.Contract.CaseAttributes;

/// <summary>
/// Marks a nested class within a test suite as an executable test case.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class TestCaseAttribute : Attribute;