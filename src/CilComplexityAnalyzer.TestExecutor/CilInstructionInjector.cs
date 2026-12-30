using CilInjection.Core;
using InstructionCounterCoreLib;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Provides an extension method to instrument the compiled student solution assembly
/// with CIL instruction-counting logic.
/// </summary>
internal static class CilInstructionInjector
{
    /// <summary>
    /// Transforms the student solution's compiled assembly bytes in-place using
    /// <see cref="CoreLibCounterStrategy"/> to inject instruction counters.
    /// </summary>
    internal static InternalTestSuite InjectCilToStudentSolution(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning CIL instruction injection in student solution.");

        if (internalTestSuite.StudentSolutionAssemblyBytes is null)
        {
            throw new InvalidOperationException("StudentSolutionAssemblyBytes is null! Ensure Compilation succeeded before injecting CIL.");
        }
        
        // Inject calls to the modified CoreLib instruction counter into the student's CIL bytecode.
        var strategy = new CoreLibCounterStrategy();
        var manager = new CilInjectionManager(strategy);

        manager.Transform(internalTestSuite.StudentSolutionAssemblyBytes);

        Console.WriteLine($"[{internalTestSuite.Name}] CIL instruction injection completed.");

        return internalTestSuite;
    }
}