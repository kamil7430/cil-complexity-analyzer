namespace CilComplexityAnalyzer.Contract;

/// <summary>
/// Base class for defining a test suite, providing configuration settings and source code access.
/// </summary>
public abstract class TestSuite
{
    /// <summary>
    /// Returns the source code of the student's solution to be compiled and tested.
    /// </summary>
    public virtual string StudentSolutionSourceCode()
        => throw new NotImplementedException();

    /// <summary>
    /// Returns the source code of the test suite itself.
    /// </summary>
    public virtual string TestSuiteSourceCode()
        => throw new NotImplementedException();

    /// <summary>
    /// Returns the execution settings and constraints for this test suite.
    /// </summary>
    public abstract TestSuiteSettings Settings();
}