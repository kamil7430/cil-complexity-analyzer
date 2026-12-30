namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Exception thrown when an assertion fails during the Assert phase of a test case.
/// </summary>
public class AssertFailedException : Exception
{
    public AssertFailedException(string? message) : base(message) { }
    public AssertFailedException(string? message, Exception? innerException) : base(message, innerException) { }
}