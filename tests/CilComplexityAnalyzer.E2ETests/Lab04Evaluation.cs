using System;
using System.Linq;
using System.Text;
using ASD;
using System.Collections.Generic;
using ASD.Graphs;

using System;
using System.Collections.Generic;
using System.Linq;
using ASD;
using ASD.Graphs;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
//[DoNotParallelize]
[Containerized(false)]
[StudentSolution(typeof(Lab04))]
public partial class Lab04Evaluation : TestSuite
{
    public abstract class Lab04TestBase : TestCase
    {
        protected abstract Graph InputGraph { get; }
        protected abstract int K { get; }
        protected abstract int ExpectedCount { get; }
        protected abstract int[] ExpectedServices { get; }

        protected Graph _g = null!;
        protected Graph _gg = null!;
        protected (int numberOfInfectedServices, int[] infectedServices) _result;

        public override void Arrange()
        {
            _g = InputGraph;
            _gg = (Graph)_g.Clone();
        }

        public override void Assert()
        {
            IsTrue(_g.Equals(_gg), "Graf wejściowy został zmodyfikowany");
            IsTrue(_result.numberOfInfectedServices == ExpectedCount, $"Zwrócono niepoprawną ilość zainfekowanych serwisów: zwrócono {_result.numberOfInfectedServices}, oczekiwano {ExpectedCount}");
            
            IsTrue(_result.infectedServices != null, "Zwrócono null zamiast listy zainfekowanych serwisów");
            if (_result.infectedServices == null) return;

            IsTrue(_result.infectedServices.Length == ExpectedCount, $"Długość listy zainfekowanych serwisów ({_result.infectedServices.Length}) nie zgadza się ze zwróconą liczbą ({_result.numberOfInfectedServices})");

            IsTrue(_result.infectedServices.Distinct().Count() == _result.infectedServices.Length, "Powtórzenia w liście zainfekowanych serwisów");

            var actualSorted = _result.infectedServices.OrderBy(x => x).ToArray();
            var expectedSorted = ExpectedServices.OrderBy(x => x).ToArray();
            IsTrue(actualSorted.SequenceEqual(expectedSorted), "Niepoprawna lista zainfekowanych serwisów");
        }
    }

    public abstract class Stage1TestBase : Lab04TestBase
    {
        protected abstract int StartService { get; }

        public override void Act()
        {
            _result = new Lab04().Stage1(_g, K, StartService);
        }
    }
    
    public abstract class Stage2TestBase : Lab04TestBase
    {
        protected abstract int[] StartServices { get; }
        protected abstract int[] TurnoffDays { get; }

        public override void Act()
        {
            _result = new Lab04().Stage2(_g, K, (int[])StartServices.Clone(), (int[])TurnoffDays.Clone());
        }
    }

    public abstract class Stage3TestBase : Lab04TestBase
    {
        protected abstract int[] StartServices { get; }
        protected abstract int[] TurnoffDays { get; }
        protected abstract int[] TurnonDays { get; }

        public override void Act()
        {
            _result = new Lab04().Stage3(
                _g,
                K,
                (int[])StartServices.Clone(),
                (int[])TurnoffDays.Clone(),
                (int[])TurnonDays.Clone());
        }
    }
    
    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case00_Stage1_Zerowy : Stage1TestBase
    {
        protected override Graph InputGraph => new Graph(1);
        protected override int K => 1;
        protected override int StartService => 0;
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case01_Stage1_ZTresci : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateExampleGraph();
        protected override int K => 3;
        protected override int StartService => 0;
        protected override int ExpectedCount => 6;
        protected override int[] ExpectedServices => [0, 1, 2, 3, 4, 5];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case02_Stage1_DuzeK : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateCycle5();
        protected override int K => 300_000;
        protected override int StartService => 3;
        protected override int ExpectedCount => 5;
        protected override int[] ExpectedServices => [0, 1, 2, 3, 4];
    }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case03_Stage1_DuzeNiK : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLargeGraph(10_000, startFromOne: true);
        protected override int K => 10_000;
        protected override int StartService => 0;
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case04_Stage1_KlikaK50_v1 : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateClique(50);
        protected override int K => 1;
        protected override int StartService => 25;
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [25];
    }

    [TestCase, InstructionCap(5_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case05_Stage1_KlikaK50_v2 : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateClique(50);
        protected override int K => 2;
        protected override int StartService => 25;
        protected override int ExpectedCount => 50;
        protected override int[] ExpectedServices => Enumerable.Range(0, 50).ToArray();
    }

    [TestCase, InstructionCap(2_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case06_Stage1_Wiatrak : Stage1TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateWindmillGraph();
        protected override int K => 4;
        protected override int StartService => 0;
        protected override int ExpectedCount => 21;
        protected override int[] ExpectedServices => Enumerable.Range(0, 25).Where(x => x != 15 && x != 18 && x != 21 && x != 24).ToArray();
    }
    
    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case07_Stage2_Zerowy : Stage2TestBase
    {
        protected override Graph InputGraph => new Graph(1);
        protected override int K => 1;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [2];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case08_Stage2_Linia_v1 : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [3, 2, 3];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case09_Stage2_Linia_v2 : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [1];
        protected override int[] TurnoffDays => [1, 1, 1];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [1];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case10_Stage2_Linia_v3 : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [0, 1, 2];
        protected override int[] TurnoffDays => [1, 1, 1];
        protected override int ExpectedCount => 3;
        protected override int[] ExpectedServices => [0, 1, 2];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case11_Stage2_AdamChoj : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [2, 3, 3];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case12_Stage2_ZTresci : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateExampleGraph();
        protected override int K => 10;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [11, 11, 3, 11, 11, 3, 11];
        protected override int ExpectedCount => 4;
        protected override int[] ExpectedServices => [0, 1, 3, 4];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case13_Stage2_DuzeK : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateCycle5();
        protected override int K => 300_000;
        protected override int[] StartServices => [3];
        protected override int[] TurnoffDays => Enumerable.Repeat(300_001, 5).ToArray();
        protected override int ExpectedCount => 5;
        protected override int[] ExpectedServices => [0, 1, 2, 3, 4];
    }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case14_Stage2_DuzeNiK : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLargeGraph(10_000, startFromOne: true);
        protected override int K => 10_000;
        protected override int[] StartServices => Enumerable.Range(0, 10_000).ToArray();
        protected override int[] TurnoffDays => Enumerable.Repeat(1, 10_000).ToArray();
        protected override int ExpectedCount => 10_000;
        protected override int[] ExpectedServices => Enumerable.Range(0, 10_000).ToArray();
    }

    [TestCase, InstructionCap(2_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case15_Stage2_Wiatrak : Stage2TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateWindmillGraph();
        protected override int K => 4;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => Enumerable.Range(0, 25).Select(x => x == 3 || x == 4 || x == 1 ? 2 : 5).ToArray();
        protected override int ExpectedCount => 6;
        protected override int[] ExpectedServices => [0, 2, 7, 8, 16, 17];
    }
    
    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case16_Stage3_Linia_v1 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 1;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 2, 2];
        protected override int[] TurnonDays => [1, 2, 2];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case17_Stage3_Linia_v2 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 3, 3];
        protected override int[] TurnonDays => [1, 3, 3];
        protected override int ExpectedCount => 2;
        protected override int[] ExpectedServices => [0, 1];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case18_Stage3_Linia_v3 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 2;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [2, 3, 3];
        protected override int[] TurnonDays => [2, 3, 3];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case19_Stage3_Linia_v4 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 3;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [4, 1, 4];
        protected override int[] TurnonDays => [4, 2, 4];
        protected override int ExpectedCount => 2;
        protected override int[] ExpectedServices => [0, 1];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case20_Stage3_Linia_v5 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(3);
        protected override int K => 3;
        protected override int[] StartServices => [0, 2];
        protected override int[] TurnoffDays => [1, 1, 4];
        protected override int[] TurnonDays => [1, 2, 4];
        protected override int ExpectedCount => 3;
        protected override int[] ExpectedServices => [0, 1, 2];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case21_Stage3_Propagacja_v1 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(4);
        protected override int K => 3;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 1, 4, 4];
        protected override int[] TurnonDays => [1, 2, 4, 4];
        protected override int ExpectedCount => 2;
        protected override int[] ExpectedServices => [0, 1];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case22_Stage3_Propagacja_v2 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(4);
        protected override int K => 4;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 1, 5, 5];
        protected override int[] TurnonDays => [1, 2, 5, 5];
        protected override int ExpectedCount => 3;
        protected override int[] ExpectedServices => [0, 1, 2];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case23_Stage3_Propagacja_v3 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(4);
        protected override int K => 5;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 1, 6, 6];
        protected override int[] TurnonDays => [1, 2, 6, 6];
        protected override int ExpectedCount => 4;
        protected override int[] ExpectedServices => [0, 1, 2, 3];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case24_Stage3_Propagacja_v4 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(4);
        protected override int K => 3;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 2, 4, 4];
        protected override int[] TurnonDays => [1, 2, 4, 4];
        protected override int ExpectedCount => 2;
        protected override int[] ExpectedServices => [0, 1];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case25_Stage3_Propagacja_v5 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLine(4);
        protected override int K => 4;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [1, 2, 5, 5];
        protected override int[] TurnonDays => [1, 2, 5, 5];
        protected override int ExpectedCount => 3;
        protected override int[] ExpectedServices => [0, 1, 2];
    }

    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case26_Stage3_ZTresci_v1 : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateExampleGraph();
        protected override int K => 4;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [5, 5, 5, 5, 1, 5, 5];
        protected override int[] TurnonDays => [5, 5, 5, 5, 3, 5, 5];
        protected override int ExpectedCount => 5;
        protected override int[] ExpectedServices => [0, 1, 2, 3, 4];
    }

    [TestCase, InstructionCap(100_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case27_Stage3_DuzeNiK : Stage3TestBase
    {
        protected override Graph InputGraph => Lab04GraphHelper.CreateLargeGraph(10_000, startFromOne: false);
        protected override int K => 10_000;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => Enumerable.Range(1, 10_000).ToArray();
        protected override int[] TurnonDays => Enumerable.Range(2, 10_000).ToArray();
        protected override int ExpectedCount => 10_000;
        protected override int[] ExpectedServices => Enumerable.Range(0, 10_000).ToArray();
    }
    
    [TestCase, InstructionCap(1_000_000), TimeoutMs(30_000), MemoryMb(512)]
    public partial class Case28_Stage3_TestSzefa : Stage3TestBase
    {
        protected override Graph InputGraph
        {
            get
            {
                var h = new Graph(2);
                h.AddEdge(0, 1);
                return h;
            }
        }
        protected override int K => 9;
        protected override int[] StartServices => [0];
        protected override int[] TurnoffDays => [4, 1];
        protected override int[] TurnonDays => [10, 7];
        protected override int ExpectedCount => 1;
        protected override int[] ExpectedServices => [0];
    }
    
    
}

public static class Lab04GraphHelper
{
    public static Graph CreateLine(int n)
    {
        var g = new Graph(n);
        for (int i = 0; i < n - 1; i++)
            g.AddEdge(i, i + 1);
        return g;
    }

    public static Graph CreateExampleGraph()
    {
        var g = new Graph(7);
        g.AddEdge(0, 1);
        g.AddEdge(1, 2);
        g.AddEdge(2, 3);
        g.AddEdge(3, 0);
        g.AddEdge(0, 4);
        g.AddEdge(4, 5);
        g.AddEdge(5, 6);
        return g;
    }

    public static Graph CreateCycle5()
    {
        var g = new Graph(5);
        g.AddEdge(0, 1);
        g.AddEdge(1, 2);
        g.AddEdge(2, 3);
        g.AddEdge(3, 4);
        g.AddEdge(4, 0);
        return g;
    }

    public static Graph CreateLargeGraph(int n, bool startFromOne)
    {
        var g = new Graph(n);
        for (int i = startFromOne ? 1 : 0; i < n - 1; i++)
        {
            g.AddEdge(i, i + 1);
            g.AddEdge(i, n - i - 1);
        }
        return g;
    }

    public static Graph CreateClique(int n)
    {
        var g = new Graph(n);
        for (int i = 0; i < n; i++)
        for (int j = i + 1; j < n; j++)
            g.AddEdge(i, j);
        return g;
    }

    public static Graph CreateWindmillGraph()
    {
        var g = new Graph(25);
        g.AddEdge(0, 1); g.AddEdge(1, 6); g.AddEdge(6, 14); g.AddEdge(14, 15);
        g.AddEdge(1, 5); g.AddEdge(5, 13); g.AddEdge(13, 15);
        g.AddEdge(0, 2); g.AddEdge(2, 7); g.AddEdge(7, 16); g.AddEdge(16, 18);
        g.AddEdge(2, 8); g.AddEdge(8, 17); g.AddEdge(17, 18);
        g.AddEdge(0, 4); g.AddEdge(4, 9); g.AddEdge(9, 19); g.AddEdge(19, 21);
        g.AddEdge(4, 10); g.AddEdge(10, 20); g.AddEdge(20, 21);
        g.AddEdge(0, 3); g.AddEdge(3, 11); g.AddEdge(11, 22); g.AddEdge(22, 24);
        g.AddEdge(3, 12); g.AddEdge(12, 23); g.AddEdge(23, 24);
        return g;
    }
}
