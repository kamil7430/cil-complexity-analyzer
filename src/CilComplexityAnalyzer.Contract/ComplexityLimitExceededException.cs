namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Exception thrown when the executed student code exceeds the allowed CIL instruction complexity limit.
/// </summary>
public class ComplexityLimitExceededException : Exception
{
    public ComplexityLimitExceededException(string? message) : base(message) { }
    public ComplexityLimitExceededException(string? message, Exception? innerException) : base(message, innerException) { }
}