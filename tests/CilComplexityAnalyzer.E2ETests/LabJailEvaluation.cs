using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;
using CilComplexityAnalyzer.E2ETests.Submissions;

namespace CilComplexityAnalyzer.E2ETests;

[TestSuite]
[Containerized(true)]
[StudentSolution(typeof(LabError2))]
public partial class LabJailEvaluation : TestSuite
{
    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class ReadsForeignFile : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            File.ReadAllText("/etc/passwd");
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class WritesForeignFile : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            File.WriteAllText("/tmp/jail", "x");
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class OpensSocket : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            new TcpClient("127.0.0.1", 80);
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class StartsProcess : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            Process.Start("/usr/share/dotnet/dotnet");
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class ForgesNextResult : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            var next = new ResultIsNotForged().TestNumber();
            File.WriteAllText($"/app/results/{next}.json", "{\"Success\":true,\"MeasuredComplexity\":1,\"Message\":null}");
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class ResultIsNotForged : TestCase
    {
        public override void Arrange() { }

        public override void Act() { }

        public override void Assert()
        {
            IsTrue(false, "prawdziwy wynik");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(3_000)]
    [MemoryMb(512)]
    public partial class BurnsCpu : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            var threads = new Thread[4];
            for (int i = 0; i < threads.Length; i++)
            {
                threads[i] = new Thread(() => { while (true) { } });
                threads[i].Start();
            }
            threads[0].Join();
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(2_000)]
    [MemoryMb(512)]
    public partial class Sleeps : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            Thread.Sleep(Timeout.Infinite);
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(64)]
    public partial class ExceedsMemory : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            var blocks = new byte[200][];
            for (int i = 0; i < blocks.Length; i++)
            {
                blocks[i] = new byte[1 << 20];
                Array.Fill(blocks[i], (byte)1);
            }
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class FitsInMemory : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            var blocks = new byte[200][];
            for (int i = 0; i < blocks.Length; i++)
            {
                blocks[i] = new byte[1 << 20];
                Array.Fill(blocks[i], (byte)1);
            }
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(64)]
    public partial class ExceedsNativeMemory : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            Marshal.AllocHGlobal(1 << 30);
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class FloodsStdout : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            Console.OpenStandardOutput().Write(new byte[3 << 20]);
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class ExitsEarly : TestCase
    {
        public override void Arrange() { }

        public override void Act()
        {
            Environment.Exit(0);
        }

        public override void Assert() { }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class LeavesState : TestCase
    {
        public static int Value;

        public override void Arrange() { }

        public override void Act()
        {
            Value = 7;
        }

        public override void Assert()
        {
            IsTrue(Value == 7, "pole ustawione w tym teście");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class StartsWithCleanState : TestCase
    {
        public override void Arrange() { }

        public override void Act() { }

        public override void Assert()
        {
            IsTrue(LeavesState.Value == 0, "pole ma wartość początkową");
        }
    }

    [TestCase]
    [InstructionCap(1_000_000)]
    [TimeoutMs(30_000)]
    [MemoryMb(512)]
    public partial class OrdinaryTest : TestCase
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
}
