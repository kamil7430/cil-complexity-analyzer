using System;
using System.Collections.Generic;
using System.Linq;
using ASD;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(false)]
[StudentSolution(typeof(Lab08))]
public partial class Lab08Evaluation : TestSuite
{
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case00_Stage1_Przyklad1 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 2, 0, 1, 0 },
                { 2, 3, 1, 1 },
                { 1, 1, 0, 1 }
            };
            _m = new (int row, int col)[] { (0, 2), (2, 0), (2, 1), (2, 3) };
            _solutions = new int[,]
            {
                { 0, 1, 2 },
                { 0, 1, 3 },
                { 0, 2, 3 },
                { 1, 2, 3 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case01_Stage1_Przyklad2 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 1, 1, 0, 0 },
                { 1, 1, 1, 1 },
                { 1, 1, 0, 1 }
            };
            _m = new (int row, int col)[] { (2, 1), (2, 3) };
            _solutions = new int[,]
            {
                { 0, 1 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case02_Stage1_BrakRozwiazan : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 1, 0, 1, 0 },
                { 1, 0, 1, 0 },
                { 1, 0, 1, 0 },
                { 1, 0, 1, 0 },
                { 1, 0, 1, 0 }
            };
            _m = new (int row, int col)[] { (0, 1), (3, 1), (3, 3), (4, 3) };
            _solutions = new int[,] { };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case03_Stage1_JednaKolumna : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 3 },
                { 4 },
                { 3 },
                { 100000 },
                { 5 },
                { 10 }
            };
            _m = new (int row, int col)[] { (0, 0), (2, 0), (3, 0), (4, 0) };
            _solutions = new int[,]
            {
                { 0, 1, 2 },
                { 0, 1, 3 },
                { 0, 2, 3 },
                { 1, 2, 3 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case04_Stage1_JedenWiersz : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 4, 2, 0, 1, 0 }
            };
            _m = new (int row, int col)[] { (0, 0), (0, 1), (0, 3), (0, 4) };
            _solutions = new int[,]
            {
                { 0, 1, 2 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(10_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case05_Stage1_Losowy1 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m) = Lab08Helper.RandomStage1(20, 20, 10, 3, 42);
            _solutions = new int[,] { { 0, 8 }, { 2, 8 }, { 3, 8 }, { 6, 8 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case06_Stage1_Losowy2 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m) = Lab08Helper.RandomStage1(50, 60, 15, 5, 123);
            _solutions = new int[,] { { 0, 1, 2, 4, 5, 6, 7, 8, 9, 11, 12, 13, 14 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case07_Stage1_Losowy3 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[,] _solutions = null!;
        private (int savedNum, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m) = Lab08Helper.RandomStage1(60, 50, 15, 3, 321);
            _solutions = new int[,]
            {
                { 1, 2, 5, 6, 8, 10 },
                { 1, 2, 5, 6, 8, 13 },
                { 1, 2, 5, 8, 10, 13 },
                { 1, 5, 6, 8, 10, 13 },
                { 2, 5, 6, 8, 10, 13 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage1(_p, _m);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage1(_p, _m, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case08_Stage2_Przyklad1 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 1, 1, 0, 0 },
                { 1, 1, 1, 1 },
                { 1, 1, 0, 1 }
            };
            _m = new (int row, int col)[] { (2, 1), (2, 3) };
            _w = new int[] { 1000, 400 };
            _k = 100;
            _bestCost = 700;
            _solutions = new List<List<int>> { new List<int> { 0 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case09_Stage2_Przyklad2 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 1, 1, 0, 0 },
                { 1, 1, 1, 1 },
                { 1, 1, 0, 1 }
            };
            _m = new (int row, int col)[] { (2, 1), (2, 3) };
            _w = new int[] { 1000, 5000 };
            _k = 100;
            _bestCost = 5100;
            _solutions = new List<List<int>> { new List<int> { 0, 1 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case10_Stage2_NieOplacaSie : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 5, 5, 5, 5, 5 },
                { 5, 5, 5, 5, 5 },
                { 5, 5, 5, 5, 5 },
                { 5, 5, 5, 5, 5 },
                { 5, 5, 5, 5, 5 }
            };
            _m = new (int row, int col)[] { (0, 4), (1, 1), (3, 4) };
            _w = new int[] { 10, 20, 30 };
            _k = 50;
            _bestCost = 0;
            _solutions = new List<List<int>> { new List<int>() };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case11_Stage2_Losowy1 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 4, 0, 2, 2 },
                { 4, 3, 0, 3 },
                { 4, 2, 0, 0 },
                { 2, 0, 2, 3 }
            };
            _m = new (int row, int col)[] { (2, 0), (1, 2), (3, 1), (0, 2), (2, 2) };
            _w = new int[] { 4, 4, 1, 2, 5 };
            _k = 1;
            _bestCost = 2;
            _solutions = new List<List<int>> { new List<int> { 0, 3 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case12_Stage2_Losowy2 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m, _w, _k) = Lab08Helper.RandomStage2(6, 5, 5, 7, 5, 5, 768);
            _bestCost = 0;
            _solutions = new List<List<int>> { new List<int>(), new List<int> { 1 } };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(5_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case13_Stage2_Losowy3 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            _p = new int[,]
            {
                { 5, 0, 3, 2, 5, 4, 0, 4 },
                { 5, 2, 0, 0, 3, 0, 3, 3 },
                { 4, 0, 2, 4, 5, 1, 4, 1 },
                { 5, 2, 1, 3, 4, 3, 4, 4 },
                { 0, 1, 4, 0, 1, 4, 5, 0 },
                { 0, 0, 3, 1, 4, 0, 3, 2 },
                { 1, 4, 3, 5, 4, 5, 5, 4 },
                { 2, 1, 3, 2, 2, 2, 0, 2 }
            };
            _m = new (int row, int col)[]
            {
                (6, 2), (7, 2), (1, 4), (3, 7), (2, 3),
                (4, 6), (5, 4), (6, 5), (2, 7), (7, 6)
            };
            _w = new int[] { 5, 1, 2, 1, 4, 5, 2, 3, 3, 4 };
            _k = 1;
            _bestCost = 0;
            _solutions = new List<List<int>>
            {
                new List<int>(),
                new List<int> { 2 },
                new List<int> { 4 },
                new List<int> { 2, 4 },
                new List<int> { 8 },
                new List<int> { 2, 8 },
                new List<int> { 4, 8 },
                new List<int> { 2, 4, 8 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case14_Stage2_DuzyLosowy1 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m, _w, _k) = Lab08Helper.RandomStage2(30, 10, 12, 8, 100, 5, 948);
            _bestCost = 85;
            _solutions = new List<List<int>>
            {
                new List<int> { 1, 8 },
                new List<int> { 0, 1, 8 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    [TestCase]
    [InstructionCap(50_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class Case15_Stage2_DuzyLosowy2 : TestCase
    {
        private int[,] _p = null!;
        private (int row, int col)[] _m = null!;
        private int[] _w = null!;
        private int _k;
        private int _bestCost;
        private List<List<int>> _solutions = null!;
        private (int bestProfit, int[] Saved) _result;

        public override void Arrange()
        {
            (_p, _m, _w, _k) = Lab08Helper.RandomStage2(16, 18, 10, 8, 1000, 100, 948);
            _bestCost = 3446;
            _solutions = new List<List<int>>
            {
                new List<int> { 0, 1, 4, 5, 6, 7, 9 }
            };
        }

        public override void Act()
        {
            var studentLab = new Lab08();
            _result = studentLab.Stage2(_p, _m, _w, _k);
            if (_result.Saved != null)
                Array.Sort(_result.Saved);
        }

        public override void Assert()
        {
            CheckStage2(_p, _m, _bestCost, _solutions, _result);
        }
    }

    private static void CheckStage1(
        int[,] P,
        (int row, int col)[] M,
        int[,] solutions,
        (int savedNum, int[] Saved) answer)
    {
        if (solutions.Length == 0)
        {
            TestCase.IsTrue(answer.savedNum == 0, $"Rozwiązanie nie istnieje, a zwrócono savedNum={answer.savedNum} > 0");
            return;
        }

        TestCase.IsTrue(answer.savedNum == solutions.GetLength(1), $"Zwrócono savedNum={answer.savedNum}, powinno być {solutions.GetLength(1)}");
        TestCase.IsTrue(answer.Saved != null && answer.Saved.Length == solutions.GetLength(1), $"savedNum OK, ale Saved ma rozmiar {answer.Saved?.Length ?? 0}, powinno być {solutions.GetLength(1)}");

        bool found = false;
        for (int i = 0; i < solutions.GetLength(0); ++i)
        {
            bool ok = true;
            for (int j = 0; j < solutions.GetLength(1); ++j)
            {
                if (solutions[i, j] != answer.Saved![j])
                {
                    ok = false;
                    break;
                }
            }
            if (ok)
            {
                found = true;
                break;
            }
        }

        TestCase.IsTrue(found, "Liczba maszyn OK, ale zwrócono złe maszyny");

        foreach (int idx in answer.Saved!)
        {
            TestCase.IsTrue(P[M[idx].row, M[idx].col] > 0, $"Zwrócono maszynę {idx}, dla której wartość w tablicy P wynosi 0");
        }
    }

    private static void CheckStage2(
        int[,] P,
        (int row, int col)[] M,
        int bestCost,
        List<List<int>> solutions,
        (int bestProfit, int[] Saved) answer)
    {
        TestCase.IsTrue(answer.bestProfit >= 0, $"Zwrócono ujemny zysk {answer.bestProfit}");
        TestCase.IsTrue(answer.bestProfit == bestCost, $"Zwrócono zły zysk. Jest {answer.bestProfit}, powinno być {bestCost}");
        TestCase.IsTrue(answer.Saved != null, "Zwrócono null zamiast tablicy uratowanych maszyn");

        bool found = false;
        foreach (var solution in solutions)
        {
            if (solution.Count != answer.Saved!.Length)
                continue;

            bool ok = true;
            for (int i = 0; i < solution.Count; i++)
            {
                if (solution[i] != answer.Saved[i])
                {
                    ok = false;
                    break;
                }
            }
            if (ok)
            {
                found = true;
                break;
            }
        }

        foreach (int idx in answer.Saved!)
        {
            TestCase.IsTrue(P[M[idx].row, M[idx].col] > 0, $"Zwrócono maszynę {idx}, dla której wartość w tablicy P wynosi 0");
        }

        TestCase.IsTrue(found, "Zysk OK, ale zwrócono złe maszyny");
    }
}

public static class Lab08Helper
{
    public static (int[,] P, (int row, int col)[] M) RandomStage1(int h, int w, int numMachines, int maxP, int seed)
    {
        var random = new Random(seed);
        int[,] P = new int[h, w];
        for (int r = 0; r < h; ++r)
            for (int c = 0; c < w; ++c)
                P[r, c] = random.Next(0, maxP);

        var M = GenerateDistinctPairs(h, w, numMachines, random);
        return (P, M);
    }

    public static (int[,] P, (int row, int col)[] M, int[] W, int k) RandomStage2(int h, int w, int numMachines, int maxP, int maxW, int maxK, int seed)
    {
        var random = new Random(seed);
        int[,] P = new int[h, w];
        for (int r = 0; r < h; ++r)
            for (int c = 0; c < w; ++c)
                P[r, c] = random.Next(0, maxP + 1);

        var M = GenerateDistinctPairs(h, w, numMachines, random);
        int[] W = new int[numMachines];
        for (int i = 0; i < numMachines; ++i)
            W[i] = random.Next(1, maxW + 1);

        int k = random.Next(1, maxK + 1);
        return (P, M, W, k);
    }

    private static (int row, int col)[] GenerateDistinctPairs(int h, int w, int n, Random random)
    {
        var distinctPairs = new HashSet<(int row, int col)>();
        while (distinctPairs.Count < n)
        {
            int x = random.Next(0, h);
            int y = random.Next(0, w);
            distinctPairs.Add((x, y));
        }
        return distinctPairs.ToArray();
    }
}