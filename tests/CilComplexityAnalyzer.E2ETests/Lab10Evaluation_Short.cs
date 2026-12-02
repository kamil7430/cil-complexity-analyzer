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
public partial class Lab10Evaluation_Short : TestSuite
{
    public abstract class Lab10Case : TestCase
    {
        private readonly int _expected;
        private readonly Func<(Graph G, int[] Color)> _build;
        private Graph _g = null!;
        private int[] _color = null!;
        private int[] _result = null!;

        protected Lab10Case(int expected, Func<(Graph G, int[] Color)> build)
        {
            _expected = expected;
            _build = build;
        }

        public override void Arrange() => (_g, _color) = _build();

        public override void Act()
        {
            var studentLab = new Lab10();
            _result = studentLab.FindLongestRepetition((Graph)_g.Clone(), (int[])_color.Clone());
        }

        public override void Assert() => CheckRepetition(_g, _color, _expected, _result);
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case00_Small_PojedynczyWierzcholek() : Lab10Case(0, () => Lab10Helper_Short.Single(1)) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case01_Small_KrawedzBezPowtorzenia() : Lab10Case(0, () => Lab10Helper_Short.Edge([1, 2])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case02_Small_KrawedzZPowtorzeniem() : Lab10Case(2, () => Lab10Helper_Short.Edge([1, 1])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case03_Small_SciezkaBezPowtorzen() : Lab10Case(0, () => Lab10Helper_Short.Path([1, 2, 3, 2, 1, 3, 2, 3, 1, 2])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case04_Small_SciezkaZPowtorzeniem() : Lab10Case(6, () => Lab10Helper_Short.Path([2, 3, 2, 1, 3, 2, 1, 2, 3, 1])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case05_Small_KwadratSciezkiBezPowtorzen() : Lab10Case(0, () => Lab10Helper_Short.PathSq([1, 2, 3, 4, 1, 5, 4, 3, 2, 5])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case06_Small_KwadratSciezkiZPowtorzeniem() : Lab10Case(8, () => Lab10Helper_Short.PathSq([1, 2, 3, 4, 8, 1, 9, 2, 3, 4])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case07_Small_PetersenZPowtorzeniem() : Lab10Case(6, () => Lab10Helper_Short.Petersen([3, 2, 4, 3, 2, 1, 5, 1, 6, 4])) { }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case08_Small_PetersenBezPowtorzenia() : Lab10Case(0, () => Lab10Helper_Short.Petersen([3, 2, 4, 3, 6, 7, 6, 1, 5, 4])) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case09_Small_Losowy0() : Lab10Case(6, () => Lab10Helper_Short.CreateSmallRandomCase(0)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case10_Small_Losowy1() : Lab10Case(4, () => Lab10Helper_Short.CreateSmallRandomCase(1)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case11_Small_Losowy2() : Lab10Case(2, () => Lab10Helper_Short.CreateSmallRandomCase(2)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case12_Small_Losowy3() : Lab10Case(0, () => Lab10Helper_Short.CreateSmallRandomCase(3)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case13_Small_Losowy4() : Lab10Case(2, () => Lab10Helper_Short.CreateSmallRandomCase(4)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case14_Small_Losowy5() : Lab10Case(0, () => Lab10Helper_Short.CreateSmallRandomCase(5)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case15_Small_Losowy6() : Lab10Case(2, () => Lab10Helper_Short.CreateSmallRandomCase(6)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case16_Small_Losowy7() : Lab10Case(2, () => Lab10Helper_Short.CreateSmallRandomCase(7)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case17_Small_Losowy8() : Lab10Case(2, () => Lab10Helper_Short.CreateSmallRandomCase(8)) { }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case18_Medium_KlikaBezPowtorzen() : Lab10Case(0, () => Lab10Helper_Short.CreateClique(13)) { }

    [TestCase, InstructionCap(10_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case19_Medium_KwadratSciezkiZPowtorzeniem() : Lab10Case(16, () => Lab10Helper_Short.PathSquareTest(8)) { }

    [TestCase, InstructionCap(10_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case20_Medium_KwadratSciezkiPermutacja() : Lab10Case(16, () => Lab10Helper_Short.PathSquarePerm(8)) { }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case21_Medium_Losowy0() : Lab10Case(0, () => Lab10Helper_Short.CreateMediumRandomCase(0)) { }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case22_Medium_Losowy1() : Lab10Case(4, () => Lab10Helper_Short.CreateMediumRandomCase(1)) { }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case23_Medium_Losowy2() : Lab10Case(0, () => Lab10Helper_Short.CreateMediumRandomCase(2)) { }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case24_Medium_Losowy3() : Lab10Case(8, () => Lab10Helper_Short.CreateMediumRandomCase(3)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case25_Medium_Losowy4() : Lab10Case(18, () => Lab10Helper_Short.CreateMediumRandomCase(4)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case26_Medium_Losowy5() : Lab10Case(12, () => Lab10Helper_Short.CreateMediumRandomCase(5)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case27_Medium_Losowy6() : Lab10Case(12, () => Lab10Helper_Short.CreateMediumRandomCase(6)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case28_Medium_Losowy7() : Lab10Case(16, () => Lab10Helper_Short.CreateMediumRandomCase(7)) { }

    [TestCase, InstructionCap(10_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case29_Large_KlikaBezPowtorzen() : Lab10Case(0, () => Lab10Helper_Short.CreateClique(150)) { }

    [TestCase, InstructionCap(500_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case30_Large_KwadratSciezkiZPowtorzeniem() : Lab10Case(160, () => Lab10Helper_Short.PathSquareTest(80)) { }

    [TestCase, InstructionCap(500_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case31_Large_KwadratSciezkiPermutacja() : Lab10Case(160, () => Lab10Helper_Short.PathSquarePerm(80)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case32_Large_Losowy0() : Lab10Case(4, () => Lab10Helper_Short.CreateLargeRandomCase(0)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case33_Large_Losowy1() : Lab10Case(0, () => Lab10Helper_Short.CreateLargeRandomCase(1)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case34_Large_Losowy2() : Lab10Case(0, () => Lab10Helper_Short.CreateLargeRandomCase(2)) { }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case35_Large_Losowy3() : Lab10Case(6, () => Lab10Helper_Short.CreateLargeRandomCase(3)) { }

    [TestCase, InstructionCap(1_000_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case36_Large_Losowy4() : Lab10Case(42, () => Lab10Helper_Short.CreateLargeRandomCase(4)) { }

    [TestCase, InstructionCap(1_000_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case37_Large_Losowy5() : Lab10Case(38, () => Lab10Helper_Short.CreateLargeRandomCase(5)) { }

    [TestCase, InstructionCap(1_000_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case38_Large_Losowy6() : Lab10Case(30, () => Lab10Helper_Short.CreateLargeRandomCase(6)) { }

    [TestCase, InstructionCap(1_000_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case39_Large_Losowy7() : Lab10Case(48, () => Lab10Helper_Short.CreateLargeRandomCase(7)) { }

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


public static class Lab10Helper_Short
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

    public static (Graph G, int[] color) Single(int c) => (new Graph(1), new[] { c });

    public static (Graph G, int[] color) Edge(int[] c)
    {
        var g = new Graph(2);
        g.AddEdge(0, 1);
        return (g, c);
    }

    public static (Graph G, int[] color) Path(int[] c) => (CreatePath(c.Length), c);

    public static (Graph G, int[] color) PathSq(int[] c) => (CreatePathSquare(c.Length), c);

    public static (Graph G, int[] color) Petersen(int[] c) => (CreatePetersenGraph(), c);

    public static (Graph G, int[] color) PathSquareTest(int n)
    {
        MakePathSquareTest(n, out var g, out var c);
        return (g, c);
    }

    public static (Graph G, int[] color) PathSquarePerm(int n)
    {
        MakePathSquareTest(n, out var g, out var c);
        MakeRandomPermutation(g, c, out var g2, out var c2, 1343);
        return (g2, c2);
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