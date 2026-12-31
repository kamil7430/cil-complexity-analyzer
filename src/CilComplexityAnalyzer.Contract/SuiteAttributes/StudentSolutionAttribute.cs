namespace CilComplexityAnalyzer.Contract.SuiteAttributes;

/// <summary>
/// Specifies the student solution type to be tested by this test suite.
/// </summary>
/// <param name="studentSolutionType">The <see cref="Type"/> representing the student's implementation.</param>
[AttributeUsage(AttributeTargets.Class)]
public class StudentSolutionAttribute(Type studentSolutionType) : Attribute
{
    /// <summary>
    /// The type representing the student's solution under test.
    /// </summary>
    public Type StudentSolutionType { get; } = studentSolutionType;
}