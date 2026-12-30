using System.Diagnostics;
using CilInjection.Cli;
using CilInjection.Core;
using InstructionCounterCoreLib;

if (!CliOptions.TryParse(args, out var options, out var error))
{
    if (error is not null)
    {
        Console.Error.WriteLine($"Błąd: {error}");
        Console.Error.WriteLine();
    }

    CliOptions.PrintUsage();
    return error is null ? 0 : 1;
}

var sw = Stopwatch.StartNew();

var strategy = new CoreLibCounterStrategy();
var manager = new CilInjectionManager(strategy);
var instrumenter = new AssemblyInstrumenter(manager);

Console.WriteLine($"Cel: {options!.TargetPath}");
Console.WriteLine();

var results = instrumenter.InstrumentPath(options);
sw.Stop();

var okCount = results.Count(r => r.Status == FileStatus.Instrumented);
var skippedCount = results.Count(r => r.Status == FileStatus.SkippedNative);
var failedCount = results.Count(r => r.Status == FileStatus.Failed);

Console.WriteLine();
Console.WriteLine($"Zakończono w {sw.Elapsed.TotalSeconds:F2}s | Zmodyfikowano: {okCount} | Pominięto (natywne): {skippedCount} | Błędy: {failedCount}");

return failedCount == 0 ? 0 : 1;