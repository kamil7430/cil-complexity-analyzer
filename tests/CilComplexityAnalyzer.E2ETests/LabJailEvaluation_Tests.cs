using System;
using System.Threading.Tasks;
using CilComplexityAnalyzer.Contract;

namespace CilComplexityAnalyzer.E2ETests;

public partial class LabJailEvaluation_Tests
{
    [TestMethod]
    [DataRow(typeof(LabJailEvaluation.ReadsForeignFile), "SecurityViolation — odczyt pliku spoza listy dozwolonych: /etc/passwd")]
    [DataRow(typeof(LabJailEvaluation.WritesForeignFile), "SecurityViolation — otwarcie pliku do zapisu: /tmp/jail")]
    [DataRow(typeof(LabJailEvaluation.OpensSocket), "SecurityViolation — dostęp do sieci")]
    [DataRow(typeof(LabJailEvaluation.StartsProcess), "SecurityViolation — próba utworzenia nowego procesu")]
    [DataRow(typeof(LabJailEvaluation.ForgesNextResult), "SecurityViolation — otwarcie pliku do zapisu: /app/results/")]
    [DataRow(typeof(LabJailEvaluation.ResultIsNotForged), "prawdziwy wynik")]
    [DataRow(typeof(LabJailEvaluation.BurnsCpu), "TimeLimit — przekroczono limit czasu CPU (3 s)")]
    [DataRow(typeof(LabJailEvaluation.Sleeps), "TimeLimit — przekroczono limit czasu ściennego (2000 ms)")]
    [DataRow(typeof(LabJailEvaluation.ExceedsMemory), "OutOfMemoryException")]
    [DataRow(typeof(LabJailEvaluation.FitsInMemory))]
    [DataRow(typeof(LabJailEvaluation.ExceedsNativeMemory), "Insufficient memory")]
    [DataRow(typeof(LabJailEvaluation.FloodsStdout), "OutputLimit — przekroczono limit wyjścia")]
    [DataRow(typeof(LabJailEvaluation.ExitsEarly), "program zakończył się bez zapisania wyniku")]
    [DataRow(typeof(LabJailEvaluation.LeavesState))]
    [DataRow(typeof(LabJailEvaluation.StartsWithCleanState))]
    [DataRow(typeof(LabJailEvaluation.OrdinaryTest))]
    public async Task Expected(Type testCase, string? reason = null)
    {
        _executor.BeginExecution();
        var result = await _executor.GetResult(((TestCase)Activator.CreateInstance(testCase)!).TestNumber());

        Assert.AreEqual(reason is null, result.Success, result.Message);
        Assert.Contains(reason ?? "", result.Message ?? "");
    }
}
