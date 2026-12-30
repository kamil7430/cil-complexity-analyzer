namespace CilComplexityAnalyzer.Contract.CaseAttributes;

/// <summary>
/// Specifies the maximum allowed memory limit (in megabytes) for executing a test case.
/// </summary>
/// <param name="memoryMb">The memory limit in megabytes.</param>
[AttributeUsage(AttributeTargets.Class)]
public class MemoryMbAttribute(long memoryMb) : Attribute
{
    /// <summary>
    /// Maximum allowed memory usage in megabytes.
    /// </summary>
    public long MemoryMb { get; } = memoryMb;
}