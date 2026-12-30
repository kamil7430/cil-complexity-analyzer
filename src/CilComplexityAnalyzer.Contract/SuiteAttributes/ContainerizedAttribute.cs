namespace CilComplexityAnalyzer.Contract.SuiteAttributes;

/// <summary>
/// Specifies whether the test suite should be executed inside an isolated container environment.
/// </summary>
/// <param name="containerized">True to run in a container; false to run directly on the host.</param>
[AttributeUsage(AttributeTargets.Class)]
public class ContainerizedAttribute(bool containerized) : Attribute
{
    /// <summary>
    /// Indicates whether container isolation is enabled for this test suite.
    /// </summary>
    public bool Containerized { get; } = containerized;
}