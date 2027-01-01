using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using CilComplexityAnalyzer.Contract;
using CilComplexityAnalyzer.Contract.CaseAttributes;
using CilComplexityAnalyzer.Contract.SuiteAttributes;

namespace CilComplexityAnalyzer.ContainerWorker;

/// <summary>
/// Entry point for the container worker responsible for loading and executing student tests
/// while measuring CIL instruction complexity via an instrumented runtime.
/// </summary>
public static class Program
{
    private static TextWriter? _originalStdout;
    private static int _testNo = 0;

    // Resolve the instruction counter type and its methods from the modified CoreLib using reflection.
    // Delegates are cached to minimize overhead during test execution.
    private static readonly Type _counterType = 
        typeof(object).Assembly.GetType("InstructionCounterCoreLib.GlobalCounterContainer")
        ?? throw new InvalidOperationException("Could not find GlobalCounterContainer in System.Private.CoreLib.");
    private static readonly Func<long> _getCounterMethod = 
        _counterType.GetMethod("GetCounter")?.CreateDelegate<Func<long>>()
        ?? throw new InvalidOperationException("Could not find GetCounter method.");
    private static readonly Action _resetCounterMethod = 
        _counterType.GetMethod("ResetCounter")?.CreateDelegate<Action>()
        ?? throw new InvalidOperationException("Could not find ResetCounter method.");
    
    internal static void Main(string[] args)
    {
        // The jail starts a separate worker process for each test and passes its number.
        _testNo = int.Parse(args[0]);

        // Handle missing assembly resolution by loading the Graphs dependency from the container path.
        AssemblyLoadContext.Default.Resolving +=
            (alc, an) => an.Name == "Graphs" ? alc.LoadFromAssemblyPath("/app/Graphs.dll") : null;
        
        try
        {
            _originalStdout = Console.Out;

            var assembly = Assembly.LoadFrom(Paths.TestSuiteDllPath);
            Debug("Loaded test suite assembly");

            Execute(assembly, WriteResult);
        }
        catch (Exception e)
        {
            WriteFailureAndExit($"Internal error: {e.Message}");
        }
    }

    /// <summary>
    /// Orchestrates loading the student solution, discovering tests, and running the requested one.
    /// </summary>
    public static void Execute(Assembly assembly, Action<TestResult> writeResult)
    {
        // Silence standard output to prevent student code from polluting worker logs.
        _originalStdout = Console.Out;
        Console.SetOut(TextWriter.Null);

        // Extract and load the compiled student solution embedded as a manifest resource inside the test suite.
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

        PerformSingleTest(testCasesSorted.ElementAt(_testNo), writeResult);

        Console.SetOut(_originalStdout);
    }

    /// <summary>
    /// Locates the single [TestSuite] class and returns all its nested [TestCase] types.
    /// </summary>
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

    /// <summary>
    /// Instantiates test case objects and orders them by their TestNumber() return value.
    /// </summary>
    internal static IEnumerable<object> ActivateAndSortTestCases(Type[] testCases)
        => testCases.Select(c => Activator.CreateInstance(c)!)
            .OrderBy(o => o.GetType().GetMethod("TestNumber")!.Invoke(o, null)!);

    /// <summary>
    /// Executes the Arrange-Act-Assert lifecycle for a single test, measuring instruction count during Act.
    /// </summary>
    internal static void PerformSingleTest(object testCase, Action<TestResult> writeResult)
    {
        var arrangeMethod = testCase.GetType().GetMethod("Arrange")
            ?? throw new ContainerWorkerException("Could not find Arrange method");
        var actMethod = testCase.GetType().GetMethod("Act")
            ?? throw new ContainerWorkerException("Could not find Act method");
        var assertMethod = testCase.GetType().GetMethod("Assert")
            ?? throw new ContainerWorkerException("Could not find Assert method");

        // Phase 1: Arrange (setup without counting instructions)
        try
        {
            arrangeMethod.Invoke(testCase, null);
            Debug("Invoked Arrange");
        }
        catch (TargetInvocationException e)
        {
            throw new ContainerWorkerException("Exception thrown in Arrange method", e.InnerException);
        }

        // Phase 2: Act (execute student code and record instruction complexity)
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

        // Phase 3: Assert (verify results without counting instructions)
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
    
    /// <summary>
    /// Serializes the test result to the JSON file of the executed test.
    /// </summary>
    private static void WriteResult(TestResult result)
    {
        using var file = File.Open(Paths.ResultsJsonPath(_testNo), FileMode.CreateNew);
        var json = JsonSerializer.SerializeToUtf8Bytes(result);
        file.Write(json);
        Debug($"Wrote json: {Encoding.UTF8.GetString(json)}");
    }
        
    /// <summary>
    /// Records a fatal worker error as a failed test result and terminates the process.
    /// </summary>
    private static void WriteFailureAndExit(string message)
    {
        WriteResult(new TestResult(false, null, message));
        Debug($"Exiting due to failure: {message}");
        Environment.Exit(1);
    }

    //[Conditional("DEBUG")]
    private static void Debug(string message)
    {
        // Write directly to the saved stdout stream so logs remain visible while Console.Out is suppressed.
        _originalStdout?.WriteLine(message);
    }
}