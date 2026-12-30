namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Exception thrown when an error occurs during the test execution pipeline,
/// such as compilation failures, static analysis violations, or runtime errors.
/// </summary>
internal class TestExecutionException : Exception
{
    internal TestExecutionException(string? message) : base(message) { }
    internal TestExecutionException(string? message, Exception? innerException) : base(message, innerException) { }
}