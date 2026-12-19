using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;
using CilComplexityAnalyzer.E2ETests.Submissions;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(true)]
[StudentSolution(typeof(LabLiveDemo))]
public partial class LabLiveDemoEvaluation : TestSuite
{
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case1 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.subWithDot(5, 3);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 2u, "subWithDot(5, 3) == 2");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case2 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.subWithDot(4, 4);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 0u, "subWithDot(4, 4) == 0");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case3 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.subWithDot(3, 5);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 0u, "subWithDot(3, 5) == 0 (brak przekręcenia uint)");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case4 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.subWithDot(0, 7);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 0u, "subWithDot(0, 7) == 0");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case5 : TestCase
    {
        private uint _wynik1;
        private uint _wynik2;
        private uint _wynik3;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik1 = LabLiveDemo.subWithDot(uint.MaxValue, 0);
            _wynik2 = LabLiveDemo.subWithDot(uint.MaxValue, uint.MaxValue);
            _wynik3 = LabLiveDemo.subWithDot(0, uint.MaxValue);
        }

        public override void Assert()
        {
            IsTrue(_wynik1 == uint.MaxValue, "subWithDot(MaxValue, 0) == MaxValue");
            IsTrue(_wynik2 == 0u, "subWithDot(MaxValue, MaxValue) == 0");
            IsTrue(_wynik3 == 0u, "subWithDot(0, MaxValue) == 0");
        }
    }


    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case6 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.sgn(17);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 1u, "sgn(17) == 1");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case7 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.sgn(0);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 0u, "sgn(0) == 0");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case8 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.sgn(1);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 1u, "sgn(1) == 1");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case9 : TestCase
    {
        private uint _wynik;

        public override void Arrange() { }

        public override void Act()
        {
            _wynik = LabLiveDemo.sgn(uint.MaxValue);
        }

        public override void Assert()
        {
            IsTrue(_wynik == 1u, "sgn(MaxValue) == 1");
        }
    }
}