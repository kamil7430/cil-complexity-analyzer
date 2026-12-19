using System.Diagnostics;
using System.Runtime.InteropServices;
using CilInjection.Core.Tests.Infrastructure.Compilers;
using InstructionCounterCoreLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;

namespace CilInjection.Core.Tests.Integration;

[TestClass]
[TestCategory("RuntimeE2E")]
[DoNotParallelize]
public class CoreLibCollectionsRuntimeTests
{
    public TestContext TestContext { get; set; } = null!;

    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromSeconds(120);

    private static readonly string[] AllScenarios =
    {
        "Baseline", "ListAdd", "ListContains", "ListLoop", "HashSetAdd", "HashSetContains",
        "DictionaryFill", "DictionaryLookup", "QueueRoundTrip", "ArraySort", "NestedLoopList", "ListInsertFront"
    };

    private static readonly int[] Sizes = { 50, 200, 800 };

    private static string _sandboxDir = null!;
    private static string _probeExePath = null!;
    private static CilInjectionManager _manager = null!;
    private static Dictionary<string, string> _results = null!;

    private const string WorkloadSource = """
        using System;
        using System.Collections.Generic;

        namespace CollectionsWorkload;

        public static class Scenarios
        {
            private static Action _reset = null!;
            private static Func<long> _get = null!;
            private static long _count;

            public static long Run(int unused)
            {
                var counter = typeof(object).Assembly.GetType("__NS__.__TYPE__")!;
                _reset = (Action)Delegate.CreateDelegate(typeof(Action), counter.GetMethod("ResetCounter")!);
                _get = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), counter.GetMethod("GetCounter")!);

                var scenarios = new (string Name, Func<int, long> Body)[]
                {
                    ("Baseline", Baseline),
                    ("ListAdd", ListAdd),
                    ("ListContains", ListContains),
                    ("ListLoop", ListLoop),
                    ("HashSetAdd", HashSetAdd),
                    ("HashSetContains", HashSetContains),
                    ("DictionaryFill", DictionaryFill),
                    ("DictionaryLookup", DictionaryLookup),
                    ("QueueRoundTrip", QueueRoundTrip),
                    ("ArraySort", ArraySort),
                    ("NestedLoopList", NestedLoopList),
                    ("ListInsertFront", ListInsertFront),
                };

                foreach (var n in new[] { 800, 200, 50 })
                    foreach (var s in scenarios) s.Body(n);

                var runs = new (int N, string Tag)[] { (50, "50"), (200, "200"), (800, "800"), (200, "200_B"), (200, "200_C") };
                var lines = new List<string>();

                foreach (var run in runs)
                {
                    foreach (var s in scenarios)
                    {
                        long check = s.Body(run.N);
                        lines.Add(s.Name + "_" + run.Tag + "=" + _count);
                        lines.Add(s.Name + "_" + run.Tag + "_check=" + check);
                    }
                }

                var consoleType = Type.GetType("System.Console, System.Console")!;
                var writeLine = consoleType.GetMethod("WriteLine", new[] { typeof(string) })!;
                foreach (var line in lines)
                {
                    writeLine.Invoke(null, new object[] { line });
                }
                return 0;
            }

            private static List<int> Fill(int n)
            {
                var list = new List<int>();
                for (int i = 0; i < n; i++) list.Add(i);
                return list;
            }

            private static long Baseline(int n)
            {
                long x = 0;
                _reset();
                for (int i = 0; i < n; i++) x += i;
                _count = _get();
                return x;
            }

            private static long ListAdd(int n)
            {
                var list = new List<int>();
                _reset();
                for (int i = 0; i < n; i++) list.Add(i);
                _count = _get();
                return list.Count;
            }

            private static long ListContains(int n)
            {
                var list = Fill(n);
                _reset();
                bool found = list.Contains(n - 1);
                _count = _get();
                return found ? 1 : 0;
            }

            private static long ListLoop(int n)
            {
                var list = Fill(n);
                int target = n - 1;
                bool found = false;
                _reset();
                for (int i = 0; i < n; i++)
                {
                    if (list[i] == target) { found = true; break; }
                }
                _count = _get();
                return found ? 1 : 0;
            }

            private static long HashSetAdd(int n)
            {
                var set = new HashSet<int>();
                _reset();
                for (int i = 0; i < n; i++) set.Add(i);
                _count = _get();
                return set.Count;
            }

            private static long HashSetContains(int n)
            {
                var set = new HashSet<int>();
                for (int i = 0; i < n; i++) set.Add(i);
                _reset();
                bool found = set.Contains(n - 1);
                _count = _get();
                return found ? 1 : 0;
            }

            private static long DictionaryFill(int n)
            {
                var dict = new Dictionary<int, int>();
                _reset();
                for (int i = 0; i < n; i++) dict[i] = i;
                _count = _get();
                return dict.Count;
            }

            private static long DictionaryLookup(int n)
            {
                var dict = new Dictionary<int, int>();
                for (int i = 0; i < n; i++) dict[i] = i;
                _reset();
                bool found = dict.TryGetValue(n - 1, out _);
                _count = _get();
                return found ? 1 : 0;
            }

            private static long QueueRoundTrip(int n)
            {
                var queue = new Queue<int>();
                long sum = 0;
                _reset();
                for (int i = 0; i < n; i++) queue.Enqueue(i);
                while (queue.Count > 0) sum += queue.Dequeue();
                _count = _get();
                return sum;
            }

            private static long ArraySort(int n)
            {
                var array = new int[n];
                for (int i = 0; i < n; i++) array[i] = n - i;
                _reset();
                Array.Sort(array);
                _count = _get();

                for (int i = 1; i < n; i++)
                    if (array[i - 1] > array[i]) return 0;
                return 1;
            }

            private static long NestedLoopList(int n)
            {
                var list = Fill(n);
                long equalPairs = 0;
                _reset();
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (list[i] == list[j]) equalPairs++;
                    }
                }
                _count = _get();
                return equalPairs;
            }

            private static long ListInsertFront(int n)
            {
                var list = new List<int>();
                _reset();
                for (int i = 0; i < n; i++) list.Insert(0, i);
                _count = _get();
                return list.Count;
            }
        }
        """;

    [ClassInitialize]
    public static void ClassInit(TestContext _)
    {
        _sandboxDir = Path.Combine(Path.GetTempPath(), $"CoreLibCollections_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sandboxDir);

        var probeCsproj = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "CilInjection.RuntimeProbe", "CilInjection.RuntimeProbe.csproj"));

        var rid = RuntimeInformation.RuntimeIdentifier;
        RunProcess("dotnet", $"publish \"{probeCsproj}\" -c Release -r {rid} --self-contained true -o \"{_sandboxDir}\"");

        _manager = new CilInjectionManager(new CoreLibCounterStrategy());

        InstrumentFileInPlace(Path.Combine(_sandboxDir, "System.Private.CoreLib.dll"));

        var exeName = OperatingSystem.IsWindows() ? "CilInjection.RuntimeProbe.exe" : "CilInjection.RuntimeProbe";
        _probeExePath = Path.Combine(_sandboxDir, exeName);

        var source = WorkloadSource
            .Replace("__NS__", CoreLibCounterMetadata.TargetNamespace)
            .Replace("__TYPE__", CoreLibCounterMetadata.TargetTypeName);

        var workloadDll = Path.Combine(_sandboxDir, $"CollectionsWorkload_{Guid.NewGuid():N}.dll");
        using (var module = TestAssemblyGenerator.CompileToModule(source, "CollectionsWorkload"))
        {
            _manager.Transform(module);
            module.Write(workloadDll);
        }

        _results = RunProbeAndParse($"--external \"{workloadDll}\" CollectionsWorkload.Scenarios Run");
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        try
        {
            if (Directory.Exists(_sandboxDir))
                Directory.Delete(_sandboxDir, recursive: true);
        }
        catch { }
    }

    [TestMethod]
    public void Workload_ProducesAllMeasurements()
    {
        foreach (var name in AllScenarios)
        {
            foreach (var tag in new[] { "50", "200", "800", "200_B", "200_C" })
            {
                Assert.IsTrue(_results.ContainsKey($"{name}_{tag}"), $"Brak wyniku {name}_{tag}.");
                Assert.IsTrue(_results.ContainsKey($"{name}_{tag}_check"), $"Brak sumy kontrolnej {name}_{tag}_check.");
            }
        }

        TestContext.WriteLine($"{"Scenariusz",-18}{"n=50",12}{"n=200",12}{"n=800",12}{"x (200->800)",14}");
        foreach (var name in AllScenarios)
        {
            TestContext.WriteLine($"{name,-18}{Count(name, "50"),12:N0}{Count(name, "200"),12:N0}{Count(name, "800"),12:N0}{Ratio(name),14:F2}");
        }
    }

    [TestMethod]
    public void Instrumentation_DoesNotChangeProgramResults()
    {
        foreach (var name in AllScenarios)
        {
            foreach (var n in Sizes)
            {
                var actual = long.Parse(_results[$"{name}_{n}_check"]);
                Assert.AreEqual(ExpectedCheck(name, n), actual, $"{name} (n={n}): zły wynik programu po instrumentacji.");
            }
        }
    }

    [TestMethod]
    // Trzy pomiary dla n=200 w jednym procesie. Pierwszy może się różnić (rozgrzewka), ale drugi i trzeci muszą być identyczne.
    public void Measurements_AreDeterministic_AfterFirstRun()
    {
        foreach (var name in AllScenarios)
        {
            TestContext.WriteLine($"{name,-18} 1: {Count(name, "200"),10:N0}   2: {Count(name, "200_B"),10:N0}   3: {Count(name, "200_C"),10:N0}");
        }

        var mismatches = AllScenarios
            .Where(name => Count(name, "200_B") != Count(name, "200_C"))
            .Select(name => $"{name}: {Count(name, "200_B")} vs {Count(name, "200_C")}")
            .ToList();

        Assert.AreEqual(0, mismatches.Count,
            "Pomiary 2 i 3 się różnią (to szum, nie rozgrzewka): " + string.Join("; ", mismatches));
    }

    [TestMethod]
    public void CollectionInternals_AreCounted_NotOnlyCallingCode()
    {
        var baseline = Slope("Baseline");
        var listAdd = Slope("ListAdd");
        var dictFill = Slope("DictionaryFill");

        TestContext.WriteLine($"Nachylenie (instrukcji na element): pętla={baseline:F1}, ListAdd={listAdd:F1}, DictionaryFill={dictFill:F1}");

        Assert.IsTrue(listAdd - baseline > 8,
            $"List.Add wygląda na liczone tylko po stronie wołającego (Add={listAdd:F1}, pętla={baseline:F1}).");
        Assert.IsTrue(dictFill - baseline > 8,
            $"Dictionary: liczone tylko po stronie wołającego (Fill={dictFill:F1}, pętla={baseline:F1}).");
    }

    [TestMethod]
    public void Complexity_LinearOperations_GrowLinearly()
    {
        foreach (var name in new[] { "Baseline", "ListAdd", "ListLoop", "HashSetAdd", "DictionaryFill", "QueueRoundTrip" })
        {
            var ratio = Ratio(name);
            TestContext.WriteLine($"{name}: x{ratio:F2}");
            Assert.IsTrue(ratio is > 2.8 and < 5.0, $"{name} nie wygląda na O(n): x{ratio:F2}");
        }
    }

    [TestMethod]
    public void Complexity_ConstantOperations_DoNotGrow()
    {
        foreach (var name in new[] { "HashSetContains", "DictionaryLookup" })
        {
            var slope = Slope(name);
            TestContext.WriteLine($"{name}: nachylenie {slope:F3}");
            Assert.IsTrue(Math.Abs(slope) < 0.1, $"{name} nie wygląda na O(1): nachylenie {slope:F3} instrukcji na element.");
        }
    }

    [TestMethod]
    public void Complexity_ListContains_GrowsWithSize()
    {
        var slope = Slope("ListContains");
        TestContext.WriteLine($"ListContains: nachylenie {slope:F2} instrukcji na element");
        Assert.IsTrue(slope > 1.0, $"List.Contains nie rośnie z n (nachylenie {slope:F2}) - pętla w BCL niepoliczona?");
    }

    [TestMethod]
    public void Complexity_ArraySort_GrowsFasterThanLinear()
    {
        var ratio = Ratio("ArraySort");
        TestContext.WriteLine($"ArraySort: x{ratio:F2}");
        Assert.IsTrue(ratio is > 4.0 and < 8.0, $"Array.Sort nie wygląda na O(n log n): x{ratio:F2}");
    }

    [TestMethod]
    public void Complexity_NestedLoop_GrowsQuadratically()
    {
        var ratio = Ratio("NestedLoopList");
        TestContext.WriteLine($"NestedLoopList: x{ratio:F2}");
        Assert.IsTrue(ratio is > 12.0 and < 20.0, $"Zagnieżdżone pętle nie wyglądają na O(n^2): x{ratio:F2}");
    }

    [TestMethod]
    public void Info_ListInsertFront_ReportsCountedCost()
    {
        var ratio = Ratio("ListInsertFront");
        TestContext.WriteLine($"ListInsertFront: n=50 {Count("ListInsertFront", "50"):N0}, n=200 {Count("ListInsertFront", "200"):N0}, n=800 {Count("ListInsertFront", "800"):N0}, wzrost x{ratio:F2}");
        Assert.IsTrue(ratio >= 3.0, $"Wstawianie na początek powinno kosztować co najmniej liniowo: x{ratio:F2}");
    }


    private static long Count(string name, string tag) => long.Parse(_results[$"{name}_{tag}"]);

    private static double Ratio(string name) => (double)Count(name, "800") / Count(name, "200");

    private static double Slope(string name) => (Count(name, "800") - Count(name, "200")) / 600.0;

    private static long ExpectedCheck(string name, int n) => name switch
    {
        "Baseline" or "QueueRoundTrip" => (long)n * (n - 1) / 2,
        "ListAdd" or "HashSetAdd" or "DictionaryFill" or "NestedLoopList" or "ListInsertFront" => n,
        _ => 1
    };

    private static Dictionary<string, string> RunProbeAndParse(string arguments)
    {
        var (exitCode, stdout, stderr) = RunProcess(_probeExePath, arguments, throwOnError: false);

        Assert.AreEqual(0, exitCode, $"Proces zakończył się błędem.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");

        var result = new Dictionary<string, string>();
        foreach (var line in stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split('=', 2);
            if (parts.Length == 2)
                result[parts[0]] = parts[1];
        }

        return result;
    }

    private static void InstrumentFileInPlace(string dllPath)
    {
        var originalBytes = File.ReadAllBytes(dllPath);
        using var ms = new MemoryStream(originalBytes, writable: false);
        using var module = ModuleDefinition.ReadModule(ms);

        _manager.Transform(module);

        // AnyCPU, bez zależności od systemu
        module.Architecture = TargetArchitecture.I386;
        module.Attributes |= ModuleAttributes.ILOnly;
        module.Attributes &= ~(ModuleAttributes.StrongNameSigned
                               | ModuleAttributes.ILLibrary
                               | ModuleAttributes.Required32Bit
                               | ModuleAttributes.Preferred32Bit);

        module.Write(dllPath);
    }

    private static (int ExitCode, string StdOut, string StdErr) RunProcess(
        string fileName,
        string arguments,
        bool throwOnError = true)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(ProcessTimeout))
        {
            process.Kill(entireProcessTree: true);
            throw new AssertFailedException($"Polecenie '{fileName} {arguments}' przekroczyło {ProcessTimeout.TotalSeconds} s.");
        }

        var stdout = stdoutTask.GetAwaiter().GetResult();
        var stderr = stderrTask.GetAwaiter().GetResult();

        if (throwOnError && process.ExitCode != 0)
        {
            throw new AssertFailedException(
                $"Polecenie '{fileName} {arguments}' zwróciło kod {process.ExitCode}.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        }

        return (process.ExitCode, stdout, stderr);
    }
}