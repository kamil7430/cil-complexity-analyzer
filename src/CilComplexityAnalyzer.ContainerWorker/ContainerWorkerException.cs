namespace CilComplexityAnalyzer.ContainerWorker;

/// <summary>
/// Exception thrown for internal worker errors, such as missing test resources,
/// invalid test suite structure, or unexpected failures in Arrange/Assert phases.
/// </summary>
public class ContainerWorkerException : Exception
{
    public ContainerWorkerException(string? message) : base(message) { }
    public ContainerWorkerException(string? message, Exception? innerException) : base(message, innerException) { }
}