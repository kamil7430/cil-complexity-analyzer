using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;
using CilComplexityAnalyzer.E2ETests.Submissions;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(true)]
[StudentSolution(typeof(LabError1))]
public partial class LabError1Evaluation : TestSuite
{
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case1 : TestCase
    {
        private int _result;

        public override void Arrange() { }

        public override void Act()
        {
            _result = new LabError1().Factorial(5);
        }

        public override void Assert()
        {
            IsTrue(_result == 120, "5! równa się 120");
        }
    }
}
