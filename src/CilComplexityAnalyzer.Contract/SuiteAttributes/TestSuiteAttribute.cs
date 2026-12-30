namespace CilComplexityAnalyzer.Contract.SuiteAttributes;

/// <summary>
/// Marks a class as a test suite containing nested test case classes.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class TestSuiteAttribute : Attribute;