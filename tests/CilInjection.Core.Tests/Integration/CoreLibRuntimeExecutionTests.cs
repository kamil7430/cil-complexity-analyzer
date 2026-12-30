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
public class CoreLibRuntimeExecutionTests
{
    public TestContext TestContext { get; set; } = null!;
    
    private static string _sandboxDir = null!;
    private static string _probeExePath = null!;
    
    private static CilInjectionManager _manager = null!;

    
    [ClassInitialize]
    // Tworzy tymczasowy katalog, publikuje projekt CilInjection.RuntimeProbe, instrumentuje System.Private.CoreLib.dll i zapisuje ścieżkę do pliku wykonywalnego.
    public static void ClassInit(TestContext _)
    {
        _sandboxDir = Path.Combine(Path.GetTempPath(), $"CoreLibProbe_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sandboxDir);

        // Ścieżka do projektu aplikacji testowej CilInjection.RuntimeProbe.
        var probeCsproj = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "CilInjection.RuntimeProbe", "CilInjection.RuntimeProbe.csproj"));

        var rid = RuntimeInformation.RuntimeIdentifier; 

        RunProcess("dotnet", $"publish \"{probeCsproj}\" -c Release -r {rid} --self-contained true -o \"{_sandboxDir}\"");
        
        _manager = new CilInjectionManager(new CoreLibCounterStrategy());

        var coreLibPath = Path.Combine(_sandboxDir, "System.Private.CoreLib.dll");
        InstrumentFileInPlace(coreLibPath);

        var exeName = OperatingSystem.IsWindows() ? "CilInjection.RuntimeProbe.exe" : "CilInjection.RuntimeProbe";
        _probeExePath = Path.Combine(_sandboxDir, exeName);
    }

    [ClassCleanup]
    // Usuwa tymczasowy katalog po zakończeniu testów.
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
    // Uruchamia aplikację z instrumentowaną wersję CoreLib i sprawdza, czy licznik został zwiększony po wykonaniu pracy.
    public void InstrumentedCoreLib_BootsAndIncrementsCounterAtRuntime()
    {
        var values = RunProbeAndParse(string.Empty);
        LogValues(values);
        
        var delta100 = long.Parse(values["DELTA_100"]);


        Assert.IsTrue(delta100 > 0,
            $"Licznik powinien wzrosnąć, po pracy: {delta100}).");
    }
    
    [TestMethod]
    // Testuje transformację zewnętrznej biblioteki DLL przez ten sam menedżer. Uruchamia aplikację z instrumentowaną
    // wersją CoreLib i zewnetrzna .dll i sprawdza, czy zwiększa licznik podczas wykonania.
    public void ExternalDll_TransformedBySameManager_IncrementsCoreLibCounterAtRuntime()
    {
        const string sourceCode = """
            namespace ExternalWorkload;

            public static class Calculator
            {
                public static long SumLoop(int iterations)
                {
                    long sum = 0;
                    for (int i = 1; i <= iterations; i++)
                    {
                        sum += i;
                    }
                    return sum;
                }
            }
            """;

        var externalDllPath = Path.Combine(_sandboxDir, $"ExternalWorkload_{Guid.NewGuid():N}.dll");

        using (var externalModule = TestAssemblyGenerator.CompileToModule(sourceCode, "ExternalWorkload"))
        {
            _manager.Transform(externalModule);
            externalModule.Write(externalDllPath);
        }

        var args = $"--external \"{externalDllPath}\" ExternalWorkload.Calculator SumLoop";
        var values = RunProbeAndParse(args);
        LogValues(values);
        
        var delta100 = long.Parse(values["DELTA_100"]);

        Assert.IsTrue(delta100 > 0, $"Zewnętrzna .dll powinna podbić licznik w CoreLib (wynik: {delta100}).");
    }
    
    // Uruchamia proces aplikacji CilInjection.RuntimeProbe z podanymi argumentami i zwraca słownik wartości wyjściowych w formacie klucz=wartość.
    private static Dictionary<string, string> RunProbeAndParse(string arguments)
    {
        var (exitCode, stdout, stderr) = RunProcess(_probeExePath, arguments, throwOnError: false);

        Assert.AreEqual(0, exitCode, $"Proces zakończył się błędem.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");

        return stdout
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(parts => parts[0], parts => parts[1]);
    }

    // Instrumentuje plik DLL w miejscu, zapisując zmodyfikowaną wersję z powrotem do tego samego pliku.
    private static void InstrumentFileInPlace(string dllPath)
    {
        var originalBytes = File.ReadAllBytes(dllPath);
        using var ms = new MemoryStream(originalBytes, writable: false);
        using var module = ModuleDefinition.ReadModule(ms);
        
        _manager.Transform(module);

        //module.Attributes &= ~ModuleAttributes.StrongNameSigned;
        module.Architecture = TargetArchitecture.I386; // AnyCPU, bez zależności od systemu
        module.Attributes |= ModuleAttributes.ILOnly;
        module.Attributes &= ~(ModuleAttributes.StrongNameSigned
                               | ModuleAttributes.ILLibrary
                               | ModuleAttributes.Required32Bit
                               | ModuleAttributes.Preferred32Bit);

        module.Write(dllPath);
    }
    
    // Uruchamia proces z podanym plikiem wykonywalnym i argumentami, przechwytuje wyjście standardowe i błąd, a następnie zwraca kod wyjścia oraz wyjścia.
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
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(TimeSpan.FromSeconds(60));

        if (throwOnError && process.ExitCode != 0)
        {
            throw new AssertFailedException(
                $"Polecenie '{fileName} {arguments}' zwróciło kod {process.ExitCode}.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        }

        return (process.ExitCode, stdout, stderr);
    }
    
    // Loguje wartości w formacie klucz=wartość, wyrównując klucze do lewej i formatując liczby z separatorami tysięcy.
    private void LogValues(IReadOnlyDictionary<string, string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        var maxKeyLength = values.Keys.Max(k => k.Length);

        foreach (var (key, rawValue) in values)
        {
            var formattedValue = long.TryParse(rawValue, out var numericValue)
                ? $"{numericValue:N0}"
                : rawValue;

            TestContext.WriteLine($"{(key + ":").PadRight(maxKeyLength + 2)}{formattedValue}");
        }
    }
}