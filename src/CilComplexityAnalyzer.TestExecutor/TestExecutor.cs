using System.Diagnostics;
using CilComplexityAnalyzer.Contract;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Coordinates the asynchronous execution pipeline for a test suite and provides thread-safe
/// access to individual test results as they complete.
/// </summary>
public class TestExecutor
{
    private InternalTestSuite _internalTestSuite;
    private TestResult?[] _results;
    private TaskCompletionSource<bool>[] _resultsTcs;
    private int _i = 0;
    private bool _started = false;
    private Lock _startedLock = new();

    /// <summary>
    /// Initializes result buffers and completion sources for each test case in the suite.
    /// </summary>
    public TestExecutor(TestSuite testSuite, CancellationToken cancellationToken)
    {
        _internalTestSuite = new InternalTestSuite(testSuite, cancellationToken);
        var length = _internalTestSuite.TestCases.Value.Length;
        _results = new TestResult[length];
        _resultsTcs = new TaskCompletionSource<bool>[length];
        for (int i = 0; i < length; i++)
        {
            // Run continuations asynchronously so awaiting test methods don't block the execution thread.
            _resultsTcs[i] = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }
    
    /// <summary>
    /// Starts the suite analysis, compilation, CIL injection, and execution pipeline exactly once.
    /// </summary>
    public void BeginExecution()
    {
        // Double-checked locking to ensure the pipeline starts only once across concurrent test invocations.
        if (_started)
            return;

        lock (_startedLock)
        {
            if (_started)
                return;
            _started = true;
        }

        // Bypass CIL injection and run tests directly for debugging, marking all reported results as failed.
        if (Debugger.IsAttached)
        {
            Console.WriteLine($"[{_internalTestSuite.Name}] Debugger is attached. The tests will fail.");
            FillResultsWithFailures("Debugger is attached.");
        
            foreach (var testCase in _internalTestSuite.TestCases.Value)
            {
                testCase.Arrange();
                testCase.Act();
                testCase.Assert();
            }

            return;
        }
        
        // Run the full pipeline on a background thread so individual MSTest methods can await their results.
        Task.Run(() =>
        {
            Console.WriteLine($"[{_internalTestSuite.Name}] Beginning test execution.");
            try
            {
                _internalTestSuite.AnalyzeStudentSolution()
                    .CompileStudentSolution()
                    .InjectCilToStudentSolution();

                _internalTestSuite.AnalyzeTestSuite()
                    .CompileTestSuite();
                    
                foreach (var result in _internalTestSuite.Execute())
                    SetResult(_i++, result);
            }
            catch (TestExecutionException e)
            {
                Console.WriteLine($"[{_internalTestSuite.Name}] Test execution failed: {e.Message}");
                FillResultsWithFailures($"Test execution failed: {e.Message}");
            }
            catch (Exception e)
            {
                Console.WriteLine(
                    $"[{_internalTestSuite.Name}] TestExecutor internal error or uncaught exception: {e.Message}"
                );
                FillResultsWithFailures($"TestExecutor internal error or uncaught exception: {e.Message}");
            }

            Console.WriteLine($"[{_internalTestSuite.Name}] Ending test execution.");
        });
    }

    /// <summary>
    /// Stores the result for a specific test index and signals any awaiting caller.
    /// </summary>
    private void SetResult(int i, TestResult result)
    {
        _results[i] = result;
        _resultsTcs[i].SetResult(true);
    }

    /// <summary>
    /// Marks all remaining unexecuted tests as failed with the given message.
    /// </summary>
    private void FillResultsWithFailures(string message)
    {
        for (; _i < _results.Length; _i++)
        {
            SetResult(_i, new TestResult(false, null, message));
        }
    }

    /// <summary>
    /// Asynchronously waits for and returns the result of the test at the specified index.
    /// </summary>
    public async Task<TestResult> GetResult(int i)
    {
        await _resultsTcs[i].Task;
        return _results[i]!;
    }
}