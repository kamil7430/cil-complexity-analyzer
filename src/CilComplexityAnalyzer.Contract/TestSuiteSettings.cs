namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Configuration settings controlling how a test suite is executed.
/// </summary>
/// <param name="Containerized">Indicates whether the test suite should run inside an isolated container.</param>
public record TestSuiteSettings(
    bool Containerized
);