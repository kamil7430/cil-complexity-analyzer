using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.ContainerWorker;

public static class Program
{
    private static TextWriter? _originalStdout;
    private static int _testNo = 0;

    private static readonly Type _counterType = 
        typeof(object).Assembly.GetType("InstructionCounterCoreLib.GlobalCounterContainer")
        ?? throw new InvalidOperationException("Could not find GlobalCounterContainer in System.Private.CoreLib.");
    private static readonly Func<long> _getCounterMethod = 
        _counterType.GetMethod("GetCounter")?.CreateDelegate<Func<long>>()
        ?? throw new InvalidOperationException("Could not find GetCounter method.");
    private static readonly Action _resetCounterMethod = 
        _counterType.GetMethod("ResetCounter")?.CreateDelegate<Action>()
        ?? throw new InvalidOperationException("Could not find ResetCounter method.");
    
    internal static void Main(string[] _)
    {
        // make sure that Graphs.dll is loaded when is needed
        AssemblyLoadContext.Default.Resolving +=
            (alc, an) => an.Name == "Graphs" ? alc.LoadFromAssemblyPath("/app/Graphs.dll") : null;
        
        try
        {
            _originalStdout = Console.Out;

            // load test suite assembly
            var assembly = Assembly.LoadFrom(Paths.TestSuiteDllPath);
            Debug("Loaded test suite assembly");

            Execute(assembly, WriteResult);
        }
        catch (Exception e)
        {
            WriteFailureAndExit($"Internal error: {e.Message}");
        }
    }

    public static void Execute(Assembly assembly, Action<TestResult> writeResult)
    {
        // discard any writes
        _originalStdout = Console.Out;
        Console.SetOut(TextWriter.Null);

        using (var stream = assembly.GetManifestResourceStream("StudentSolution"))
        {
            if (stream is null)
                throw new ContainerWorkerException("Could not find StudentSolution in assembly resources");

            AssemblyLoadContext.Default.LoadFromStream(stream);
            Debug("Loaded student solution dll from assembly resources");
        }

        var testCases = FindAllTestCases(assembly);
        Debug($"Found {testCases.Length} TestCase types.");

        var testCasesSorted = ActivateAndSortTestCases(testCases);
        Debug("Activated and sorted test cases.");

        foreach (var testCase in testCasesSorted)
        {
            PerformSingleTest(testCase, writeResult);
        }

        Console.SetOut(_originalStdout);
    }

    internal static Type[] FindAllTestCases(Assembly assembly)
    {
        var types = assembly.GetTypes();

        var testSuiteCandidates = types.Where(t => t.GetCustomAttribute<TestSuiteAttribute>() is not null).ToArray();
        if (testSuiteCandidates.Length != 1)
        {
            throw new ContainerWorkerException($"Expected one TestSuite to find. Found {testSuiteCandidates.Length} classes.");
        }
        var testSuite = testSuiteCandidates[0];

        var testCases = testSuite.GetNestedTypes()
            .Where(t => t.GetCustomAttribute<TestCaseAttribute>() is not null)
            .ToArray();
        if (testCases.Length == 0)
        {
            throw new ContainerWorkerException("No TestCases found.");
        }
        
        return testCases;
    }

    internal static IEnumerable<object> ActivateAndSortTestCases(Type[] testCases)
        => testCases.Select(c => Activator.CreateInstance(c)!)
            .OrderBy(o => o.GetType().GetMethod("TestNumber")!.Invoke(o, null)!);

    internal static void PerformSingleTest(object testCase, Action<TestResult> writeResult)
    {
        var arrangeMethod = testCase.GetType().GetMethod("Arrange")
            ?? throw new ContainerWorkerException("Could not find Arrange method");
        var actMethod = testCase.GetType().GetMethod("Act")
            ?? throw new ContainerWorkerException("Could not find Act method");
        var assertMethod = testCase.GetType().GetMethod("Assert")
            ?? throw new ContainerWorkerException("Could not find Assert method");

        try
        {
            arrangeMethod.Invoke(testCase, null);
            Debug("Invoked Arrange");
        }
        catch (TargetInvocationException e)
        {
            throw new ContainerWorkerException("Exception thrown in Arrange method", e.InnerException);
        }

        long? complexity = null;
        try
        {
            _resetCounterMethod();
            actMethod.Invoke(testCase, null);
            complexity = _getCounterMethod();
            Debug($"Invoked Act, complexity: {complexity}");
        }
        catch (ComplexityLimitExceededException e)
        {
            writeResult(new TestResult(false, null, "Too high complexity of solution."));
            return;
        }
        catch (TargetInvocationException e)
        {
            writeResult(new TestResult(false, null, $"Unhandled exception in student code: {e.InnerException?.Message}"));
            return;
        }

        try
        {
            assertMethod.Invoke(testCase, null);
            Debug("Invoked Assert");
        }
        catch (TargetInvocationException e)
        {
            if (e.InnerException is AssertFailedException ie)
            {
                writeResult(new TestResult(false, complexity, $"Assertion failed:\n{ie.Message}"));
                return;
            }

            throw new ContainerWorkerException("Exception thrown in Assert method", e.InnerException);
        }
        
        writeResult(new TestResult(true, complexity, null));
    }
    
    private static void WriteResult(TestResult result)
    {
        using var file = File.Open(Paths.ResultsJsonPath(_testNo), FileMode.CreateNew);
        var json = JsonSerializer.SerializeToUtf8Bytes(result);
        file.Write(json);
        _testNo++;
        Debug($"Wrote json: {Encoding.UTF8.GetString(json)}");
    }
        
    private static void WriteFailureAndExit(string message)
    {
        WriteResult(new TestResult(false, null, message));
        Debug($"Exiting due to failure: {message}");
        Environment.Exit(1);
    }

    //[Conditional("DEBUG")]
    private static void Debug(string message)
    {
        _originalStdout?.WriteLine(message);
    }
}