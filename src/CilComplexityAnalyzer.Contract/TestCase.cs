namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Base class for defining an executable test case following the Arrange-Act-Assert lifecycle.
/// </summary>
public abstract class TestCase
{
    /// <summary>
    /// Returns the ordinal number used to order test execution.
    /// </summary>
    public abstract int TestNumber();

    /// <summary>
    /// Returns the execution constraints and limits specific to this test case.
    /// </summary>
    public abstract TestCaseSettings Settings();

    /// <summary>
    /// Sets up preconditions and test data without counting executed instructions.
    /// </summary>
    public abstract void Arrange();

    /// <summary>
    /// Executes the student code under test while instruction complexity is measured.
    /// </summary>
    public abstract void Act();

    /// <summary>
    /// Verifies the outcomes of the Act phase without counting executed instructions.
    /// </summary>
    public abstract void Assert();

    /// <summary>
    /// Verifies that the specified condition is true, throwing an <see cref="AssertFailedException"/> otherwise.
    /// </summary>
    public static void IsTrue(bool condition, string message)
    {
        if (!condition)
            throw new AssertFailedException(message);
    }
}