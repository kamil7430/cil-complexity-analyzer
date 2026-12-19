using System;
using ASD;
using ASD.Graphs;
using ASD.Graphs.Testing;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(false)]
[StudentSolution(typeof(Lab10))]
public partial class Lab10Evaluation : TestSuite
{
    
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case00_Small_PojedynczyWierzcholek : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = new Graph(1);
            _color = new[] { 1 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case01_Small_KrawedzBezPowtorzenia : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = new Graph(2);
            _g.AddEdge(0, 1);
            _color = new[] { 1, 2 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case02_Small_KrawedzZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = new Graph(2);
            _g.AddEdge(0, 1);
            _color = new[] { 1, 1 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 2, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case03_Small_SciezkaBezPowtorzen : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePath(10);
            _color = new[] { 1, 2, 3, 2, 1, 3, 2, 3, 1, 2 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case04_Small_SciezkaZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePath(10);
            _color = new[] { 2, 3, 2, 1, 3, 2, 1, 2, 3, 1 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 6, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case05_Small_KwadratSciezkiBezPowtorzen : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePathSquare(10);
            _color = new[] { 1, 2, 3, 4, 1, 5, 4, 3, 2, 5 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case06_Small_KwadratSciezkiZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePathSquare(10);
            _color = new[] { 1, 2, 3, 4, 8, 1, 9, 2, 3, 4 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 8, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case07_Small_PetersenZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePetersenGraph();
            _color = new[] { 3, 2, 4, 3, 2, 1, 5, 1, 6, 4 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 6, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case08_Small_PetersenBezPowtorzenia : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            _g = Lab10Helper.CreatePetersenGraph();
            _color = new[] { 3, 2, 4, 3, 6, 7, 6, 1, 5, 4 };
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert()
        {
            CheckRepetition(_g, _color, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case09_Small_Losowy0 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(0);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 6, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case10_Small_Losowy1 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(1);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 4, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case11_Small_Losowy2 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(2);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 2, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case12_Small_Losowy3 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(3);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case13_Small_Losowy4 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(4);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 2, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case14_Small_Losowy5 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(5);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case15_Small_Losowy6 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(6);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 2, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case16_Small_Losowy7 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(7);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 2, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case17_Small_Losowy8 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateSmallRandomCase(8);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 2, _result);
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case18_Medium_KlikaBezPowtorzen : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateClique(13);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(10_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case19_Medium_KwadratSciezkiZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => Lab10Helper.MakePathSquareTest(8, out _g, out _color);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 16, _result);
    }

    [TestCase]
    [InstructionCap(10_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case20_Medium_KwadratSciezkiPermutacja : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            Lab10Helper.MakePathSquareTest(8, out var p2, out var col2);
            Lab10Helper.MakeRandomPermutation(p2, col2, out _g, out _color, 1343);
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 16, _result);
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case21_Medium_Losowy0 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(0);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case22_Medium_Losowy1 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(1);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 4, _result);
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case23_Medium_Losowy2 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(2);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case24_Medium_Losowy3 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(3);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 8, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case25_Medium_Losowy4 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(4);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 18, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case26_Medium_Losowy5 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(5);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 12, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case27_Medium_Losowy6 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(6);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 12, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case28_Medium_Losowy7 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateMediumRandomCase(7);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 16, _result);
    }

    [TestCase]
    [InstructionCap(10_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case29_Large_KlikaBezPowtorzen : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateClique(150);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(500_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case30_Large_KwadratSciezkiZPowtorzeniem : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => Lab10Helper.MakePathSquareTest(80, out _g, out _color);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 160, _result);
    }

    [TestCase]
    [InstructionCap(500_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case31_Large_KwadratSciezkiPermutacja : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange()
        {
            Lab10Helper.MakePathSquareTest(80, out var p2, out var col2);
            Lab10Helper.MakeRandomPermutation(p2, col2, out _g, out _color, 1343);
        }

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 160, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case32_Large_Losowy0 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(0);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 4, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case33_Large_Losowy1 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(1);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case34_Large_Losowy2 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(2);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 0, _result);
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case35_Large_Losowy3 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(3);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 6, _result);
    }

    [TestCase]
    [InstructionCap(1_000_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case36_Large_Losowy4 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(4);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 42, _result);
    }

    [TestCase]
    [InstructionCap(1_000_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case37_Large_Losowy5 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(5);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 38, _result);
    }

    [TestCase]
    [InstructionCap(1_000_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case38_Large_Losowy6 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(6);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 30, _result);
    }

    [TestCase]
    [InstructionCap(1_000_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case39_Large_Losowy7 : TestCase
    {
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        public override void Arrange() => (_g, _color) = Lab10Helper.CreateLargeRandomCase(7);

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, 48, _result);
    }
    
    private static void CheckRepetition(Graph G, int[] color, int expectedLength, int[] answer)
    {
        if (expectedLength > 0)
        {
            TestCase.IsTrue(answer != null, "Nie znaleziono powtórzenia");
        }

        if (answer != null)
        {
            TestCase.IsTrue(answer.Length % 2 == 0, "Zwrócono tablicę nieparzystej długości");
            TestCase.IsTrue(answer.Length <= G.VertexCount, "Zwrócono tablicę dłuższą niż liczba wierzchołków grafu");

            int l = answer.Length / 2;
            for (int i = 0; i < l; i++)
            {
                TestCase.IsTrue(color[answer[i]] == color[answer[i + l]], "Zwrócona tablica nie zawiera powtórzenia");
            }

            bool[] used = new bool[G.VertexCount];
            if (answer.Length > 0)
            {
                used[answer[0]] = true;
            }

            for (int i = 1; i < answer.Length; i++)
            {
                TestCase.IsTrue(G.HasEdge(answer[i - 1], answer[i]), "Zwrócona ścieżka przechodzi po nieistniejącej krawędzi");
                TestCase.IsTrue(!used[answer[i]], "Zwrócona ścieżka odwiedza ten sam wierzchołek więcej niż raz");
                used[answer[i]] = true;
            }

            TestCase.IsTrue(answer.Length >= expectedLength, "Zwrócono za krótkie powtórzenie");
            TestCase.IsTrue(expectedLength >= answer.Length, $"Błąd w testach (znaleziono powtórzenie długości {answer.Length}, którego nie powinno być), proszę o kontakt z koordynatorem przedmiotu");
        }
    }
}

public static class Lab10Helper
{
    public static Graph CreatePath(int n)
    {
        var g = new Graph(n);
        for (int i = 0; i < n - 1; i++)
            g.AddEdge(i, i + 1);
        return g;
    }

    public static Graph CreatePathSquare(int n)
    {
        var g = CreatePath(n);
        for (int i = 0; i < n - 2; i++)
            g.AddEdge(i, i + 2);
        return g;
    }

    public static Graph CreatePetersenGraph()
    {
        var gp = new Graph(10);
        gp.AddEdge(0, 1); gp.AddEdge(0, 2); gp.AddEdge(0, 4);
        gp.AddEdge(1, 3); gp.AddEdge(1, 7);
        gp.AddEdge(2, 6); gp.AddEdge(2, 8);
        gp.AddEdge(3, 5); gp.AddEdge(3, 8);
        gp.AddEdge(4, 5); gp.AddEdge(4, 9);
        gp.AddEdge(5, 6); gp.AddEdge(6, 7);
        gp.AddEdge(7, 9); gp.AddEdge(8, 9);
        return gp;
    }

    public static (Graph G, int[] color) CreateClique(int n)
    {
        var clique = new Graph(n);
        var col = new int[n];
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                clique.AddEdge(i, j);
        for (int i = 0; i < n; i++)
            col[i] = i;
        return (clique, col);
    }

    public static (Graph G, int[] color) CreateSmallRandomCase(int targetIndex)
    {
        var rgg = new RandomGraphGenerator(10);
        var rand = new Random(10);
        Graph g = null!;
        int[] col = null!;

        for (int i = 0; i <= targetIndex; i++)
        {
            double density = i < 5 ? 0.2 : 0.15;
            g = rgg.Graph(18, density);
            col = new int[g.VertexCount];
            for (int j = 0; j < g.VertexCount; j++)
                col[j] = rand.Next(23);
        }
        return (g, col);
    }

    public static (Graph G, int[] color) CreateMediumRandomCase(int targetIndex)
    {
        var rgg = new RandomGraphGenerator(15);
        Graph g = null!;
        int[] col = null!;

        for (int i = 0; i <= targetIndex; i++)
        {
            int colors = i < 4 ? 25 : 5;
            MakeSmartRandomTest(rgg, 27, 0.12, colors, out g, out col, 13);
        }
        return (g, col);
    }

    public static (Graph G, int[] color) CreateLargeRandomCase(int targetIndex)
    {
        var rgg = new RandomGraphGenerator(16);
        Graph g = null!;
        int[] col = null!;

        for (int i = 0; i <= targetIndex; i++)
        {
            int colors = i < 4 ? 480 : 90;
            MakeSmartRandomTest(rgg, 500, 0.02, colors, out g, out col, 15);
        }
        return (g, col);
    }

    public static void MakePathSquareTest(int n, out Graph G, out int[] col)
    {
        G = new Graph(4 * n);
        for (int i = 0; i < 4 * n - 1; i++)
            G.AddEdge(i, i + 1);
        for (int i = 0; i < 4 * n - 2; i++)
            G.AddEdge(i, i + 2);
        col = new int[4 * n];
        for (int i = 0; i < n; i++)
        {
            col[2 * i] = col[2 * n + 2 * i] = 2 * i;
            col[2 * i + 1] = 2 * i + 1;
            col[2 * n + 2 * i + 1] = 2 * n + 2 * i + 1;
        }
    }

    public static void MakeSmartRandomTest(RandomGraphGenerator rgg, int n, double density, int colors, out Graph G, out int[] col, int seed = 10)
    {
        Random rand = new Random(seed);
        G = rgg.Graph(n, density);
        col = new int[n];
        int tries = 0;
        for (int i = 0; i < n; i++, tries++)
        {
            col[i] = rand.Next(colors);
            foreach (int v in G.OutNeighbors(i))
                if (v < i && col[v] == col[i])
                    i--;
            if (tries > 5 * n * colors * Math.Log10(colors))
            {
                tries = 0;
                colors++;
            }
        }
    }

    public static void MakeRandomPermutation(IGraph G, int[] c, out Graph Gout, out int[] cout, int seed = 10)
    {
        Random rand = new Random(seed);
        int[] perm = new int[G.VertexCount];
        perm[0] = 0;
        for (int i = 1; i < G.VertexCount; i++)
        {
            int posi = rand.Next(i + 1);
            for (int j = i; j >= posi + 1; j--)
                perm[j] = perm[j - 1];
            perm[posi] = i;
        }
        Gout = new Graph(G.VertexCount);
        cout = new int[c.GetLength(0)];
        for (int i = 0; i < G.VertexCount; i++)
        {
            cout[perm[i]] = c[i];
            foreach (int v in G.OutNeighbors(i))
                Gout.AddEdge(perm[i], perm[v]);
        }
    }
}

