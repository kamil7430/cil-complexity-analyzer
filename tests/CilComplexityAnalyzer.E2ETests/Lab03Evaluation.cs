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
[StudentSolution(typeof(Lab03GraphFunctions))]
public partial class Lab03Evaluation : TestSuite
{
    public abstract class ReverseTestBase : TestCase
    {
        protected abstract int Index { get; }
        private DiGraph _g = null!;
        private DiGraph _gg = null!;
        private DiGraph? _result;

        public override void Arrange()
        {
            _g = GraphHelper.GetReverseGraphs()[Index];
            _gg = (DiGraph)_g.Clone();
        }

        public override void Act() => _result = new Lab03GraphFunctions().Lab03Reverse(_g);

        public override void Assert()
        {
            IsTrue(_result != null, "Failed : null returned");
            if (_result == null) return;

            IsTrue(_result.Representation.GetType() == _g.Representation.GetType(), "Failed : invalid graph representation");
            IsTrue(_g.Equals(_gg), "Failed : graph was destroyed");
            IsTrue(_result.VertexCount == _gg.VertexCount, "Failed : bad vertex count");

            bool ok = true;
            for (int v = 0; v < _result.VertexCount; v++)
            {
                foreach (int u in _result.OutNeighbors(v))
                    if (!_gg.HasEdge(u, v)) ok = false;
                foreach (int u in _gg.OutNeighbors(v))
                    if (!_result.HasEdge(u, v)) ok = false;
            }
            IsTrue(ok, "Failed : bad result");
        }
    }

    public abstract class BipartiteTestBase : TestCase
    {
        protected abstract int Index { get; }
        protected abstract bool Expected { get; }
        private Graph _g = null!;
        private Graph _gg = null!;
        private bool _result;
        private int[]? _part;

        public override void Arrange()
        {
            _g = GraphHelper.GetBipartiteGraphs()[Index];
            _gg = (Graph)_g.Clone();
        }

        public override void Act() => _result = new Lab03GraphFunctions().Lab03IsBipartite(_g, out _part);

        public override void Assert()
        {
            IsTrue(_g.Equals(_gg), "Failed : graph was destroyed");
            IsTrue(_result == Expected, $"Failed : bad result (expected = {Expected}, actual = {_result})");

            if (_result)
                IsTrue(GraphHelper.IsProperPartition(_g, _part), "Failed : invalid partition");
            else
                IsTrue(_part == null, "Failed : part==null expected");
        }
    }

    public abstract class KruskalTestBase : TestCase
    {
        protected abstract int Index { get; }
        protected abstract int ExpectedWeight { get; }
        private Graph<int> _g = null!;
        private Graph<int> _gg = null!;
        private Graph<int>? _result;
        private int _mstwr;

        public override void Arrange()
        {
            _g = GraphHelper.GetKruskalGraphs()[Index];
            _gg = (Graph<int>)_g.Clone();
        }

        public override void Act() => _result = new Lab03GraphFunctions().Lab03Kruskal(_g, out _mstwr);

        public override void Assert()
        {
            IsTrue(_result != null, "Failed : null returned");
            if (_result == null) return;

            IsTrue(!_result.Directed, "Failed : returned graph is directed");
            IsTrue(_result.GetType() == _g.GetType(), "Failed : invalid graph representation");
            IsTrue(_g.Equals(_gg), "Failed : graph was destroyed");
            IsTrue(_mstwr == ExpectedWeight, $"Failed : bad result (expected = {ExpectedWeight}, actual = {_mstwr})");
            IsTrue(GraphHelper.IsSubtree(_g, _result, _mstwr), "Failed : wrong spanning tree");
        }
    }

    public abstract class AcyclicTestBase : TestCase
    {
        protected abstract int Index { get; }
        protected abstract bool Expected { get; }
        private Graph _g = null!;
        private Graph _gg = null!;
        private bool _result;

        public override void Arrange()
        {
            _g = GraphHelper.GetAcyclicGraphs()[Index];
            _gg = (Graph)_g.Clone();
        }

        public override void Act() => _result = new Lab03GraphFunctions().Lab03IsUndirectedAcyclic(_g);

        public override void Assert()
        {
            IsTrue(_g.Equals(_gg), "Failed : graph was destroyed");
            IsTrue(_result == Expected, $"Failed : bad result (expected = {Expected}, actual = {_result})");
        }
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case00_Reverse_0 : ReverseTestBase { protected override int Index => 0; }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case01_Reverse_1 : ReverseTestBase { protected override int Index => 1; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case02_Reverse_2 : ReverseTestBase { protected override int Index => 2; }

    [TestCase, InstructionCap(2_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case03_Reverse_3 : ReverseTestBase { protected override int Index => 3; }

    [TestCase, InstructionCap(10_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case04_Reverse_4 : ReverseTestBase { protected override int Index => 4; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case05_Bipartite_0 : BipartiteTestBase { protected override int Index => 0; protected override bool Expected => true; }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case06_Bipartite_1 : BipartiteTestBase { protected override int Index => 1; protected override bool Expected => false; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case07_Bipartite_2 : BipartiteTestBase { protected override int Index => 2; protected override bool Expected => false; }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case08_Bipartite_3 : BipartiteTestBase { protected override int Index => 3; protected override bool Expected => false; }

    [TestCase, InstructionCap(20_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case09_Bipartite_4 : BipartiteTestBase { protected override int Index => 4; protected override bool Expected => true; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case10_Kruskal_0 : KruskalTestBase { protected override int Index => 0; protected override int ExpectedWeight => -133; }

    [TestCase, InstructionCap(10_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case11_Kruskal_1 : KruskalTestBase { protected override int Index => 1; protected override int ExpectedWeight => -76248; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case12_Kruskal_2 : KruskalTestBase { protected override int Index => 2; protected override int ExpectedWeight => 9; }

    [TestCase, InstructionCap(200_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case13_Kruskal_3 : KruskalTestBase { protected override int Index => 3; protected override int ExpectedWeight => 20462; }

    [TestCase, InstructionCap(20_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case14_Kruskal_4 : KruskalTestBase { protected override int Index => 4; protected override int ExpectedWeight => 0; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case15_Acyclic_0 : AcyclicTestBase { protected override int Index => 0; protected override bool Expected => true; }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case16_Acyclic_1 : AcyclicTestBase { protected override int Index => 1; protected override bool Expected => false; }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case17_Acyclic_2 : AcyclicTestBase { protected override int Index => 2; protected override bool Expected => false; }

    [TestCase, InstructionCap(50_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case18_Acyclic_3 : AcyclicTestBase { protected override int Index => 3; protected override bool Expected => false; }

    [TestCase, InstructionCap(20_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case19_Acyclic_4 : AcyclicTestBase { protected override int Index => 4; protected override bool Expected => true; }
}

public static class GraphHelper
{
    private const int Seed = 12345;

    public static DiGraph[] GetReverseGraphs()
    {
        var rgg = new RandomGraphGenerator(Seed);
        var g = new DiGraph[5];
        g[0] = rgg.DiGraph(10, 0.7);
        g[1] = rgg.DiGraph(100, 0.1);
        rgg.SetRepresentation(new MatrixGraphRepresentation());
        g[2] = rgg.DiGraph(10, 0.5);
        g[3] = rgg.DiGraph(30, 0.1);
        g[4] = new DiGraph(50000);
        return g;
    }

    public static Graph[] GetBipartiteGraphs()
    {
        var rgg = new RandomGraphGenerator(Seed);
        var g = new Graph[5];
        g[0] = rgg.BipartiteGraph(4, 3, 0.4);
        g[1] = rgg.Graph(100, 0.1);
        g[2] = rgg.Graph(10, 0.5);
        g[3] = GraphExamples.Cycle(50001);
        g[4] = new Graph(50000);
        return g;
    }

    public static Graph<int>[] GetKruskalGraphs()
    {
        var rgg = new RandomGraphGenerator(Seed);
        var g = new Graph<int>[5];
        g[0] = rgg.WeightedGraph(5, 0.7, -99, 99);
        g[1] = rgg.WeightedGraph(100, 0.1, -999, 999);
        g[2] = rgg.WeightedGraph(10, 0.5, 1, 1);
        g[3] = rgg.AssignWeights(GraphExamples.Cycle(50000), -99, 99);
        g[4] = new Graph<int>(50000);
        return g;
    }

    public static Graph[] GetAcyclicGraphs()
    {
        var rgg = new RandomGraphGenerator(Seed);
        var g = new Graph[5];
        g[0] = rgg.Tree(7);
        g[1] = rgg.Graph(100, 0.1);
        g[2] = rgg.Graph(10, 0.5);
        g[3] = GraphExamples.Cycle(50000);
        g[4] = new Graph(50000);
        return g;
    }

    public static bool IsSubtree(Graph<int> g, Graph<int> t, int mstwr)
    {
        if (t == null) return false;
        int edges = 0;
        if (g.VertexCount != t.VertexCount) return false;
        for (int v = 0; v < t.VertexCount; ++v)
        {
            foreach (int u in t.OutNeighbors(v))
            {
                if (u < v)
                {
                    edges++;
                    mstwr -= g.GetEdgeWeight(v, u);
                }
                if (!g.HasEdge(v, u)) return false;
            }
        }
        return mstwr == 0 && edges <= g.VertexCount - 1;
    }

    public static bool IsProperPartition(Graph g, int[]? part)
    {
        if (part == null || part.Length != g.VertexCount) return false;
        for (int v = 0; v < g.VertexCount; ++v)
            if (part[v] != 1 && part[v] != 2) return false;
        for (int v = 0; v < g.VertexCount; ++v)
            foreach (int u in g.OutNeighbors(v))
                if (part[u] == part[v]) return false;
        return true;
    }
}