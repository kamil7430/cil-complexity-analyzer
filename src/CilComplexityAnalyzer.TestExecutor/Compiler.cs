using System.Text;
using CilComplexityAnalyzer.Contract;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CilComplexityAnalyzer.TestExecutor;

/// <summary>
/// Provides extension methods to compile student solutions and test suites in memory using Roslyn.
/// </summary>
internal static class Compiler
{
    private static readonly MetadataReference GraphsDllMetadataReference 
        = MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "Graphs.dll"));
    
    // Compile as a debug DLL to preserve symbols/structure for subsequent CIL instrumentation and avoid compiler
    // optimizations.
    private static readonly CSharpCompilationOptions CompilationOptions = new(
        outputKind: OutputKind.DynamicallyLinkedLibrary,
        optimizationLevel: OptimizationLevel.Debug
    );
    
    /// <summary>
    /// Validates imports and compiles the student's syntax tree into an in-memory assembly byte array.
    /// </summary>
    internal static InternalTestSuite CompileStudentSolution(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning student solution compilation.");

        if (internalTestSuite.StudentSolutionSyntaxTree is null)
            throw new NullReferenceException("Syntax tree is null! Did you run analyzer before compiler?");

        using var stream = new MemoryStream();
        var compilation = CSharpCompilation.Create(
            assemblyName: "StudentSolution", 
            syntaxTrees: [internalTestSuite.StudentSolutionSyntaxTree],
            references: [
                ..Basic.Reference.Assemblies.Net100.References.All,
                GraphsDllMetadataReference,
            ],
            options: CompilationOptions
        );
        
        // Enforce allowed namespaces before emitting the assembly.
        Console.WriteLine($"[{internalTestSuite.Name}] Scanning usings in student code.");
        StaticAnalyzer.CheckUsings(compilation, internalTestSuite.StudentSolutionSyntaxTree);

        var compilationResult = compilation.Emit(stream, cancellationToken: internalTestSuite.CancellationToken);

        if (!compilationResult.Success)
        {
            var errors = new StringBuilder("Failed to compile student code. Diagnostics:");
            foreach (var diagnostic in compilationResult.Diagnostics)
            {
                errors.Append($"\n{diagnostic}");
            }
            throw new TestExecutionException(errors.ToString());
        }
            
        stream.Seek(0, SeekOrigin.Begin);
        internalTestSuite.StudentSolutionAssemblyBytes = stream.ToArray();
        return internalTestSuite;
    }

    /// <summary>
    /// Compiles the test suite against the instrumented student assembly and embeds the student DLL
    /// as a manifest resource for runtime loading.
    /// </summary>
    internal static InternalTestSuite CompileTestSuite(this InternalTestSuite internalTestSuite)
    {
        Console.WriteLine($"[{internalTestSuite.Name}] Beginning test suite compilation.");
        
        if (internalTestSuite.TestSuiteSyntaxTree is null)
            throw new NullReferenceException("Syntax tree is null! Did you run analyzer before compiler?");
        
        using var stream = new MemoryStream();
        var compilationResult = CSharpCompilation.Create(
            assemblyName: internalTestSuite.Name, 
            syntaxTrees: [internalTestSuite.TestSuiteSyntaxTree],
            references: [
                ..Basic.Reference.Assemblies.Net100.References.All,
                MetadataReference.CreateFromImage(internalTestSuite.StudentSolutionAssemblyBytes!),
                MetadataReference.CreateFromFile(typeof(TestCase).Assembly.Location),
                GraphsDllMetadataReference,
            ],
            options: CompilationOptions
        ).Emit(
            stream,
            // Embed the compiled student solution so the ContainerWorker can load it from the test suite assembly.
            manifestResources: [
                new ResourceDescription(
                    "StudentSolution", 
                    () => new MemoryStream(internalTestSuite.StudentSolutionAssemblyBytes!), 
                    true
                ),
            ],
            cancellationToken: internalTestSuite.CancellationToken
        );

        if (!compilationResult.Success)
        {
            var errors = new StringBuilder("Failed to compile test suite. Diagnostics:");
            foreach (var diagnostic in compilationResult.Diagnostics)
            {
                errors.Append($"\n{diagnostic}");
            }
            throw new TestExecutionException(errors.ToString());
        }
        
        stream.Seek(0, SeekOrigin.Begin);
        internalTestSuite.TestSuiteAssemblyBytes = stream.ToArray();
        return internalTestSuite;
    }
}