namespace CilComplexityAnalyzer.Contract.CaseAttributes;

/// <summary>
/// Specifies the maximum allowed number of executed CIL instructions for a test case.
/// </summary>
/// <param name="instructionCap">The upper limit on executed instructions before the test fails.</param>
[AttributeUsage(AttributeTargets.Class)]
public class InstructionCapAttribute(long instructionCap) : Attribute
{
    /// <summary>
    /// Maximum allowed number of executed instructions.
    /// </summary>
    public long InstructionCap { get; } = instructionCap;
}