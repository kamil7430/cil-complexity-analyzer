namespace CilComplexityAnalyzer.Contract;

public class ComplexityLimitExceededException : Exception
{
    public ComplexityLimitExceededException(string? message) : base(message) { }
    public ComplexityLimitExceededException(string? message, Exception? innerException) : base(message, innerException) { }
}