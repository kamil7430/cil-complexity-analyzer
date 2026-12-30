using CilInjection.Core;
using InstructionCounterCoreLib;

namespace CilComplexityAnalyzer.TestExecutor;

internal static class CilInstructionInjector
{
    internal static InternalTestSuite InjectCilToStudentSolution(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning CIL instruction injection in student solution.");

        if (internalTestSuite.StudentSolutionAssemblyBytes is null)
        {
            throw new InvalidOperationException("StudentSolutionAssemblyBytes is null! Ensure Compilation succeeded before injecting CIL.");
        }
        
        var strategy = new CoreLibCounterStrategy();
        var manager = new CilInjectionManager(strategy);

        manager.Transform(internalTestSuite.StudentSolutionAssemblyBytes);

        Console.WriteLine($"[{internalTestSuite.Name}] CIL instruction injection completed.");

        return internalTestSuite;
    }
}