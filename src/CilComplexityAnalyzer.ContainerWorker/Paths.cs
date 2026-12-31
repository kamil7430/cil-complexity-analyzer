namespace CilComplexityAnalyzer.ContainerWorker;

/// <summary>
/// Defines hardcoded file system paths used by the worker inside the container environment.
/// </summary>
public static class Paths
{
    /// <summary>
    /// Path to the compiled test suite assembly containing the tests and embedded student solution.
    /// </summary>
    public const string TestSuiteDllPath = "/app/test-suite.dll";

    /// <summary>
    /// Generates the output path for the serialized JSON result of a specific test case.
    /// </summary>
    public static string ResultsJsonPath(int number) => $"/app/results/{number}.json";
}