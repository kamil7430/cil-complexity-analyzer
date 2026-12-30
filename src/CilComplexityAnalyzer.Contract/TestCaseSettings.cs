namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Resource and execution constraints applied to an individual test case.
/// </summary>
/// <param name="InstructionCap">Maximum allowed number of executed CIL instructions.</param>
/// <param name="TimeoutMs">Maximum allowed execution time in milliseconds.</param>
/// <param name="MemoryMb">Maximum allowed memory usage in megabytes.</param>
public record TestCaseSettings(
    long InstructionCap,
    long TimeoutMs,
    long MemoryMb
);