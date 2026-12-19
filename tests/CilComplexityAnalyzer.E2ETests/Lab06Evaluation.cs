using System;
using ASD;
using ASD.Graphs;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(false)]
[StudentSolution(typeof(Lab06))]
public partial class Lab06Evaluation : TestSuite
{
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case00_Stage1_Przyklad : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.CreateExampleFromDescription();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 205, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case01_Stage1_Gwiazda1 : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            _g = new DiGraph<int>(4);
            var c = new Graph<int>(4);
            Lab06GraphHelper.AddDirected(_g, c, 0, 1, 0, 1);
            Lab06GraphHelper.AddDirected(_g, c, 0, 2, 1, 0);
            Lab06GraphHelper.AddDirected(_g, c, 0, 3, 2, 0);
            _waitTime = new[] { 5, 4, 3, 2 };
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 2, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case02_Stage1_Gwiazda2 : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            _g = new DiGraph<int>(4);
            var c = new Graph<int>(4);
            Lab06GraphHelper.AddDirected(_g, c, 1, 0, 0, 1);
            Lab06GraphHelper.AddDirected(_g, c, 2, 0, 1, 0);
            Lab06GraphHelper.AddDirected(_g, c, 3, 0, 2, 0);
            _waitTime = new[] { 5, 4, 3, 2 };
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case03_Stage1_GrafPusty : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            _g = new DiGraph<int>(100);
            _waitTime = new int[100];
            Array.Fill(_waitTime, 100);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case04_Stage1_CyklSkierowany : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.CreateDirectedCycle();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 98, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case05_Stage1_CyklDuzaWaga : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.CreateCycleWithHeavyEdge();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 9, _result);
        }
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case06_Stage1_SciezkaDuzeWagi : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.CreateHeavyPath();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 247650084, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case07_Stage1_Losowy5000 : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.GenerateRandomExample(5000, 10000, 1, 200, 0, 50, 1111);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 4018, _result);
        }
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case08_Stage1_Losowy10000 : TestCase
    {
        private DiGraph<int> _g = null!;
        private int[] _waitTime = null!;
        private (int t, int l, int[] path) _result;

        public override void Arrange()
        {
            (_g, _, _waitTime) = Lab06GraphHelper.GenerateRandomExample(10000, 40000, 1, 200, 0, 50, 2137);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage1(_g, _waitTime, 0);
        }

        public override void Assert()
        {
            CheckStage1(_g, _waitTime, 0, 1940, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case09_Stage2_Przyklad : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.CreateExampleFromDescription();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 4);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 4, 215, 10, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case10_Stage2_GrafPusty_Istnieje : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            _g = new DiGraph<int>(100);
            _c = new Graph<int>(100);
            _waitTime = new int[100];
            Array.Fill(_waitTime, 100);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 0);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 0, 0, 0, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case11_Stage2_GrafPusty_Brak : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            _g = new DiGraph<int>(100);
            _c = new Graph<int>(100);
            _waitTime = new int[100];
            Array.Fill(_waitTime, 100);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 99);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 99, null, null, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case12_Stage2_CyklSkierowany : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.CreateDirectedCycle();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 9);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 9, 98, 9, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case13_Stage2_CyklTaniaKrawedz : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.CreateCycleWithHeavyEdge();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 9);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 9, 100000, 8, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case14_Stage2_CyklRownyKoszt : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.CreateCycleWithHeavyEdge();
            _c.SetEdgeWeight(9, 0, 9);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 9);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 9, 9, 9, _result);
        }
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case15_Stage2_SciezkaDuzeWagi : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.CreateHeavyPath();
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 499);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 499, 247650084, 123462357, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case16_Stage2_Losowy5000 : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.GenerateRandomExample(5000, 10000, 1, 200, 0, 50, 1111);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 4004);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 4004, null, null, _result);
        }
    }

    [TestCase]
    [InstructionCap(100_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case17_Stage2_Losowy10000 : TestCase
    {
        private DiGraph<int> _g = null!;
        private Graph<int> _c = null!;
        private int[] _waitTime = null!;
        private (int l, int c, int[] path)? _result;

        public override void Arrange()
        {
            (_g, _c, _waitTime) = Lab06GraphHelper.GenerateRandomExample(10000, 40000, 1, 200, 0, 50, 2137);
        }

        public override void Act()
        {
            var studentLab = new Lab06();
            _result = studentLab.Stage2(_g, _c, _waitTime, 0, 999);
        }

        public override void Assert()
        {
            CheckStage2(_g, _c, _waitTime, 0, 999, 2739, 115, _result);
        }
    }

    private static void CheckStage1(
        DiGraph<int> G,
        int[] waitTime,
        int s,
        int expectedLength,
        (int t, int l, int[] path) answer)
    {
        TestCase.IsTrue(answer.l == expectedLength, $"Zwrócona długość wycieczki ({answer.l}) jest inna od oczekiwanej ({expectedLength})");
        TestCase.IsTrue(answer.path != null && answer.path.Length > 0, "Długość trasy OK, ale zwrócona ścieżka jest pusta");
        TestCase.IsTrue(answer.path![0] == s, "Długość trasy OK, ale ścieżka nie zaczyna się w punkcie początkowym");
        TestCase.IsTrue(answer.path[answer.path.Length - 1] == answer.t, $"Długość trasy OK, ale ścieżka nie kończy się w zwróconym punkcie końcowym {answer.t}");

        int pathLength = 0;
        for (int i = 0; i < answer.path.Length - 1; ++i)
        {
            TestCase.IsTrue(G.HasEdge(answer.path[i], answer.path[i + 1]), $"Długość trasy OK, ale między sąsiednimi wierzchołkami na ścieżce ({answer.path[i]}, {answer.path[i + 1]}) nie ma krawędzi");
            pathLength += G.GetEdgeWeight(answer.path[i], answer.path[i + 1]);
            if (i + 1 != answer.path.Length - 1)
            {
                pathLength += waitTime[answer.path[i + 1]];
            }
        }

        TestCase.IsTrue(pathLength == expectedLength, $"Długość trasy OK, ale czas przejścia zwróconą ścieżką ({pathLength}) różni się od oczekiwanego ({expectedLength})");
    }

    private static void CheckStage2(
        DiGraph<int> G,
        Graph<int> C,
        int[] waitTime,
        int s,
        int t,
        int? expectedLength,
        int? expectedCost,
        (int l, int c, int[] path)? answer)
    {
        if (expectedLength == null)
        {
            TestCase.IsTrue(answer == null, "Zwrócono jakąś trasę, podczas gdy trasa nie istnieje");
            return;
        }

        TestCase.IsTrue(answer != null, "Zwrócono brak trasy, podczas gdy trasa istnieje");
        var res = answer!.Value;

        TestCase.IsTrue(res.c == expectedCost, $"Zwrócony koszt wycieczki ({res.c}) jest inny od oczekiwanego ({expectedCost})");
        TestCase.IsTrue(res.l == expectedLength, $"Koszt OK, ale zwrócona długość wycieczki ({res.l}) jest inna od oczekiwanej ({expectedLength})");
        TestCase.IsTrue(res.path != null && res.path.Length > 0, "Długość i koszt trasy OK, ale zwrócona ścieżka jest pusta");
        TestCase.IsTrue(res.path![0] == s, "Długość i koszt trasy OK, ale ścieżka nie zaczyna się w punkcie początkowym");
        TestCase.IsTrue(res.path[res.path.Length - 1] == t, $"Długość i koszt trasy OK, ale ścieżka nie kończy się w zwróconym punkcie końcowym {t}");

        int pathLength = 0;
        int pathCost = 0;
        for (int i = 0; i < res.path.Length - 1; ++i)
        {
            TestCase.IsTrue(G.HasEdge(res.path[i], res.path[i + 1]), $"Długość i koszt trasy OK, ale między sąsiednimi wierzchołkami na ścieżce ({res.path[i]}, {res.path[i + 1]}) nie ma krawędzi");
            pathLength += G.GetEdgeWeight(res.path[i], res.path[i + 1]);
            if (i + 1 != res.path.Length - 1)
            {
                pathLength += waitTime[res.path[i + 1]];
            }
            pathCost += C.GetEdgeWeight(res.path[i], res.path[i + 1]);
        }

        TestCase.IsTrue(pathCost == expectedCost, $"Długość i koszt trasy OK, ale koszt przejścia zwróconą ścieżką ({pathCost}) różni się od oczekiwanego ({expectedCost})");
        TestCase.IsTrue(pathLength == expectedLength, $"Długość i koszt trasy OK, ale czas przejścia zwróconą ścieżką ({pathLength}) różni się od oczekiwanego ({expectedLength})");
    }
}

public static class Lab06GraphHelper
{
    public static void AddDirected(DiGraph<int> G, Graph<int> C, int from, int to, int weight, int cost)
    {
        G.AddEdge(from, to, weight);
        C.AddEdge(from, to, cost);
    }

    public static void AddUndirected(DiGraph<int> G, Graph<int> C, int from, int to, int weight, int cost)
    {
        G.AddEdge(from, to, weight);
        G.AddEdge(to, from, weight);
        C.AddEdge(from, to, cost);
    }

    public static (DiGraph<int> G, Graph<int> C, int[] waitTime) CreateExampleFromDescription()
    {
        var G = new DiGraph<int>(6);
        var C = new Graph<int>(6);
        int[] waitTime = new int[] { 10, 40, 5, 10, 30, 30 };
        AddUndirected(G, C, 0, 1, 125, 5);
        AddUndirected(G, C, 0, 2, 75, 0);
        AddUndirected(G, C, 1, 3, 25, 5);
        AddUndirected(G, C, 3, 4, 15, 0);
        AddUndirected(G, C, 2, 3, 100, 20);
        AddUndirected(G, C, 2, 5, 120, 10);
        AddUndirected(G, C, 3, 5, 125, 0);
        return (G, C, waitTime);
    }

    public static (DiGraph<int> G, Graph<int> C, int[] waitTime) CreateDirectedCycle()
    {
        var G = new DiGraph<int>(10);
        var C = new Graph<int>(10);
        int[] waitTime = new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        for (int i = 0; i < 10; ++i)
        {
            AddDirected(G, C, i, (i + 1) % 10, 10 - i, 1);
        }
        return (G, C, waitTime);
    }

    public static (DiGraph<int> G, Graph<int> C, int[] waitTime) CreateCycleWithHeavyEdge()
    {
        var G = new DiGraph<int>(10);
        var C = new Graph<int>(10);
        int[] waitTime = new int[10];
        for (int i = 0; i < 9; ++i)
        {
            AddUndirected(G, C, i, i + 1, 1, 1);
        }
        AddUndirected(G, C, 9, 0, 100000, 8);
        return (G, C, waitTime);
    }

    public static (DiGraph<int> G, Graph<int> C, int[] waitTime) CreateHeavyPath()
    {
        var G = new DiGraph<int>(500);
        var C = new Graph<int>(500);
        var random = new Random(12345);
        int[] waitTime = new int[500];
        for (int i = 0; i < 500; ++i)
            waitTime[i] = random.Next(500000);
        for (int i = 0; i < 499; ++i)
            AddUndirected(G, C, i, i + 1, random.Next(500000), random.Next(500000));
        return (G, C, waitTime);
    }

    public static (DiGraph<int> G, Graph<int> C, int[] waitTime) GenerateRandomExample(
        int n, int m, int minTime, int maxTime, int minCost, int maxCost, int seed)
    {
        var G = new DiGraph<int>(n);
        var C = new Graph<int>(n);
        int[] waitTime = new int[n];
        var random = new Random(seed);

        for (int i = 0; i < n; ++i)
            waitTime[i] = random.Next(minTime, maxTime);

        for (int i = 0; i < m; ++i)
        {
            int from = random.Next(n), to = random.Next(n);
            while (from == to)
                to = random.Next(n);
            AddDirected(G, C, from, to, random.Next(minTime, maxTime), random.Next(minCost, maxCost));
        }

        return (G, C, waitTime);
    }
}