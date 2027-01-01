using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using CilComplexityAnalyzer.ContainerWorker;
using CilComplexityAnalyzer.Contract;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Images;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Handles execution of compiled test suites either locally in-process or inside an isolated Docker container.
/// </summary>
internal static class Executor
{
    // private const string DockerImageTag = "docker.io/kamil7430/cil-complexity-analyzer-container-worker:main";
    private const string DockerImageTag = "container-worker:latest";
    private static readonly Lazy<IImage> DockerImage = new(() => new DockerImage(DockerImageTag));
    
    // Extra buffer added to the sum of per-test timeouts to account for container startup and polling overhead.
    private const long AdditionalTimeoutMs = 20_000;
    private static readonly TimeSpan JsonFetchInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Routes test suite execution to local or containerized mode based on <see cref="TestSuiteSettings.Containerized"/>.
    /// </summary>
    internal static IEnumerable<TestResult> Execute(this InternalTestSuite internalTestSuite)
        => internalTestSuite.TestSuite.Settings().Containerized switch
        {
            false => ExecuteLocally(internalTestSuite),
            _ => ExecuteInContainer(internalTestSuite),
        };

    /// <summary>
    /// Runs the compiled test suite inside a Docker container and polls for serialized JSON test results.
    /// </summary>
    private static IEnumerable<TestResult> ExecuteInContainer(InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning code execution.");

        Console.WriteLine($"[{internalTestSuite.Name}] Building test container.");
        var limits = internalTestSuite.TestCases.Value.Select(t => t.Settings()).Select(s => $"{s.TimeoutMs}:{s.MemoryMb}");
        var container = new ContainerBuilder(DockerImage.Value)
            .WithCleanUp(true)
            .WithEnvironment("MINIJAIL_TESTS", string.Join(",", limits))
            .WithResourceMapping(
                resourceContent: internalTestSuite.TestSuiteAssemblyBytes,
                target: FilePath.Of(Paths.TestSuiteDllPath)
            ).Build();

        Console.WriteLine($"[{internalTestSuite.Name}] Starting test container.");
        container.StartAsync(internalTestSuite.CancellationToken).Wait();
        var containerExit = container.GetExitCodeAsync(internalTestSuite.CancellationToken);

        var globalTimeoutMs = internalTestSuite.TestCases.Value.Sum(t => t.Settings().TimeoutMs) + AdditionalTimeoutMs;
        var globalTimeout = DateTime.UtcNow + TimeSpan.FromMilliseconds(globalTimeoutMs);
        Console.WriteLine($"[{internalTestSuite.Name}] Global container timeout " +
            $"set to {globalTimeoutMs} ms ({globalTimeout.ToLongTimeString()}).");

        // Poll the container filesystem sequentially for each test case's result JSON file.
        for (int i = 0; i < internalTestSuite.TestCases.Value.Length; i++)
        {
            var timeoutMs = internalTestSuite.TestCases.Value[i].Settings().TimeoutMs;
            Console.WriteLine(
                $"[{internalTestSuite.Name}] Waiting for test {i} to finish (timeout is {timeoutMs} ms)."
            );

            byte[]? resultBytes = null;
            while (resultBytes is null || resultBytes.Length <= 0)
            {
                // If the global timeout expires, fail all remaining tests and stop polling.
                if (globalTimeout <= DateTime.UtcNow)
                {
                    Console.WriteLine($"[{internalTestSuite.Name}] Test container timed out!");
                    for (int j = i; j < internalTestSuite.TestCases.Value.Length; j++)
                    {
                        yield return new TestResult(false, null, "Test container timed out!");
                    }
                    yield break;
                }

                var containerExited = containerExit.IsCompletedSuccessfully;

                try
                {
                    Console.WriteLine($"[{internalTestSuite.Name}] Trying to fetch test {i} results.");
                    resultBytes = container.ReadFileAsync(Paths.ResultsJsonPath(i), internalTestSuite.CancellationToken)
                        .Result;

                    if (resultBytes.Length <= 0)
                    {
                        Thread.Sleep(JsonFetchInterval);
                    }
                }
                catch (AggregateException e)
                {
                    // FileNotFoundException is expected while the worker has not yet written the result file.
                    if (e.InnerException is not FileNotFoundException)
                    {
                        throw e.InnerException ?? e;
                    }
                        
                    Thread.Sleep(JsonFetchInterval);
                }

                // If the container simply broke, the remaining tests fail immediately.
                if (containerExited && resultBytes is not { Length: > 0 })
                {
                    Console.WriteLine($"[{internalTestSuite.Name}] Test container stopped before test {i}.");
                    for (int j = i; j < internalTestSuite.TestCases.Value.Length; j++)
                    {
                        yield return new TestResult(false, null, "Not run: test container stopped earlier.");
                    }
                    yield break;
                }
            }

            yield return JsonSerializer.Deserialize<TestResult>(resultBytes)!;
        }
    }

    /// <summary>
    /// Runs the compiled test suite locally, without any containers.
    /// </summary>
    private static IEnumerable<TestResult> ExecuteLocally(InternalTestSuite internalTestSuite)
    {
        throw new NotImplementedException();
        // var assembly = Assembly.Load(internalTestSuite.TestSuiteAssemblyBytes!);
        // var results = new BlockingCollection<TestResult>(internalTestSuite.TestCases.Value.Length);
        //
        // // Run worker execution on a background thread so results can be yielded as they arrive.
        // Task.Run(() =>
        // {
        //     ContainerWorker.Program.Execute(assembly, results.Add);
        //     results.CompleteAdding();
        // });
        //
        // foreach (var result in results.GetConsumingEnumerable(internalTestSuite.CancellationToken))
        // {
        //     yield return result;
        // }
    }
}