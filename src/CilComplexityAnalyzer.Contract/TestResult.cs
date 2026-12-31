namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Represents the outcome of executing a single test case.
/// </summary>
/// <param name="Success">True if the test passed all assertions within complexity limits; otherwise false.</param>
/// <param name="MeasuredComplexity">The number of executed CIL instructions recorded during Act, or null if execution failed before completion.</param>
/// <param name="Message">Optional error or failure details when <paramref name="Success"/> is false; otherwise null.</param>
public record TestResult(
    bool Success,
    long? MeasuredComplexity,
    string? Message
);