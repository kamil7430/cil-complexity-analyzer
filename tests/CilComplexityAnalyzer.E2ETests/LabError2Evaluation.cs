using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;
using CilComplexityAnalyzer.E2ETests.Submissions;

namespace CilComplexityAnalyzer.E2ETests;

// Case3 zabija swojego workera (RuntimeError), a pozostałe testy mają przejść, bo każdy działa w osobnym procesie.
[TestSuite]
[Containerized(true)]
[StudentSolution(typeof(LabError2))]
public partial class LabError2Evaluation : TestSuite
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
            _result = new LabError2().Factorial(1);
        }

        public override void Assert()
        {
            IsTrue(_result == 1, "1! równa się 1");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case2 : TestCase
    {
        private int _result;

        public override void Arrange() { }

        public override void Act()
        {
            _result = new LabError2().Factorial(5);
        }

        public override void Assert()
        {
            IsTrue(_result == 120, "5! równa się 120");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case3 : TestCase
    {
        private int _result;

        public override void Arrange() { }

        public override void Act()
        {
            _result = new LabError2().Factorial(0);
        }

        public override void Assert()
        {
            IsTrue(_result == 1, "0! równa się 1");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case4 : TestCase
    {
        private int _result;

        public override void Arrange() { }

        public override void Act()
        {
            _result = new LabError2().Factorial(3);
        }

        public override void Assert()
        {
            IsTrue(_result == 6, "3! równa się 6");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case5 : TestCase
    {
        private int _result;

        public override void Arrange() { }

        public override void Act()
        {
            _result = new LabError2().Factorial(4);
        }

        public override void Assert()
        {
            IsTrue(_result == 24, "4! równa się 24");
        }
    }
}
