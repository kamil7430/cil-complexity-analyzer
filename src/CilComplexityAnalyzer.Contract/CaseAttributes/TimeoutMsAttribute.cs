namespace CilComplexityAnalyzer.Contract.CaseAttributes;

/// <summary>
/// Specifies the maximum allowed execution time (in milliseconds) for a test case.
/// </summary>
/// <param name="timeoutMs">The timeout limit in milliseconds.</param>
[AttributeUsage(AttributeTargets.Class)]
public class TimeoutMsAttribute(long timeoutMs) : Attribute
{
    /// <summary>
    /// Maximum allowed execution time in milliseconds.
    /// </summary>
    public long TimeoutMs { get; } = timeoutMs;
}