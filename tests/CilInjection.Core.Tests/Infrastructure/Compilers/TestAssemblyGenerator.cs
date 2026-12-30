using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Mono.Cecil;

namespace CilInjection.Core.Tests.Infrastructure.Compilers;

/// <summary>
/// Uniwersalny generator zestawów (.dll) na potrzeby testów jednostkowych.
/// Obsługuje kompilację w pamięci (RAM -> byte[]) oraz kompilację do plików tymczasowych na dysku (-> Type, FilePath).
/// </summary>
public static class TestAssemblyGenerator
{
    private static readonly MetadataReference[] DefaultReferences = new[]
    {
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location)
    };
    
    private const string DefaultAssemblyName = "DefaultTestAssembly";
    private const string DefaultTypeName = "Container";
    
    private static readonly Lazy<byte[]> SyntheticCoreLibBytes = new(CompileSyntheticCoreLibBytes);

    private static (string, string, string) DefaultSourceCode(string? assemblyName, string? typeName)
    {
        assemblyName = assemblyName ?? DefaultAssemblyName;
        typeName = typeName ?? DefaultTypeName;

        return ($@"
        namespace {assemblyName};

        public static class {typeName}
        {{
            public static long Counter;
            public static long GetCounter() => Counter;
            public static void ResetCounter() => Counter = 0;
        }}", assemblyName, typeName);
    }
        
    #region Kompilacja do ModuleDefinition w pamięci RAM

    /// <summary>
    /// Kompiluje kod C# i zwraca go bezpośrednio jako obiekt Mono.Cecil ModuleDefinition.
    /// </summary>
    public static ModuleDefinition CompileToModule(string sourceCode, string assemblyName = "TestAssembly")
    {
        var bytes = CompileToBytes(sourceCode, assemblyName);
        return ModuleDefinition.ReadModule(new MemoryStream(bytes));
    }

    /// <summary>
    /// Generuje domyślny moduł Mono.Cecil ModuleDefinition na bazie domyślnej klasy kontenera.
    /// </summary>
    public static ModuleDefinition CreateDefaultModule(string? assemblyName = null)
    {
        (string sourceCode, assemblyName, _) = DefaultSourceCode(assemblyName, null);
        return CompileToModule(sourceCode, assemblyName);
    }
    
    public static ModuleDefinition CreateSyntheticCoreLibModule()
    {
        var ms = new MemoryStream(SyntheticCoreLibBytes.Value, writable: false);
        return ModuleDefinition.ReadModule(ms, new ReaderParameters { InMemory = true });
    }
    
    #endregion

    #region Kompilacja do bajtów w pamięci RAM (byte[])

    /// <summary>
    /// Kompiluje podany kod C# wyłącznie w pamięci RAM i zwraca bajty biblioteki .dll.
    /// </summary>
    public static byte[] CompileToBytes(string sourceCode, string assemblyName = "TestAssembly")
    {
        var compilation = CreateCompilation(sourceCode, assemblyName);

        using var memoryStream = new MemoryStream();
        EmitResult emitResult = compilation.Emit(memoryStream);

        EnsureCompilationSuccess(emitResult, assemblyName);

        return memoryStream.ToArray();
    }

    /// <summary>
    /// Generuje domyślne bajty biblioteki .dll z prostą klasą kontenera.
    /// </summary>
    public static byte[] CreateDefaultBytes(string? assemblyName = null)
    {
        (string sourceCode, assemblyName, _) = DefaultSourceCode(assemblyName, null);

        return CompileToBytes(sourceCode, assemblyName);
    }

    #endregion

    #region Kompilacja do pliku tymczasowego na dysku (Type, FilePath)

    /// <summary>
    /// Kompiluje kod C# bezpośrednio do pliku .dll w folderze Temp, ładuje zestaw i zwraca typ markerowy oraz ścieżkę do pliku.
    /// </summary>
    public static (Type MarkerType, string FilePath) CompileToTempDll(
        string sourceCode,
        string typeName,
        string assemblyName = "TestAssembly")
    {
        string filePath = Path.Combine(Path.GetTempPath(), $"{assemblyName}_{Guid.NewGuid():N}.dll");
        string fullTypeName = $"{assemblyName}.{typeName}";

        var compilation = CreateCompilation(sourceCode, assemblyName);

        EmitResult emitResult = compilation.Emit(filePath);

        EnsureCompilationSuccess(emitResult, assemblyName);

        var assembly = Assembly.LoadFrom(filePath);
        var markerType = assembly.GetType(fullTypeName)
            ?? throw new InvalidOperationException($"Nie odnaleziono typu '{typeName}' w wygenerowanym zestawie '{assemblyName}'.");

        return (markerType, filePath);
    }

    /// <summary>
    /// Generuje domyślny plik tymczasowy .dll na dysku z podstawową klasą i zwraca załadowany typ oraz ścieżkę.
    /// </summary>
    public static (Type MarkerType, string FilePath) CreateDefaultTempDll(
        string? assemblyName = null, 
        string? typeName = null)
    {
        (string sourceCode, assemblyName, typeName) = DefaultSourceCode(assemblyName, typeName);
        
        return CompileToTempDll(sourceCode, typeName, assemblyName);
    }

    #endregion

    #region Helpery wewnętrzne
    
    private static CSharpCompilation CreateCompilation(string sourceCode, string assemblyName)
    {
        // Wskazujemy jawnie CSharp10 lub Preview, aby odblokować file-scoped namespaces
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp10);
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode, parseOptions);

        return CSharpCompilation.Create(
            assemblyName,
            new[] { syntaxTree },
            DefaultReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static void EnsureCompilationSuccess(EmitResult emitResult, string assemblyName)
    {
        if (!emitResult.Success)
        {
            var errors = string.Join("\n", emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.GetMessage()));

            throw new InvalidOperationException($"Kompilacja zestawu C# '{assemblyName}' nie powiodła się:\n{errors}");
        }
    }
    
    private static byte[] CompileSyntheticCoreLibBytes()
    {
        const string minimalCoreLibSource = """
                                            namespace System
                                            {
                                                public class Object { }
                                                public abstract class ValueType { }
                                                public abstract class Enum : ValueType { }
                                                public struct Void { }
                                                public struct Boolean { }
                                                public struct Int32 { }
                                                public struct Int64 { }
                                                public abstract class Attribute { }
                                                public enum AttributeTargets { All = 32767 }
                                                public sealed class AttributeUsageAttribute : Attribute
                                                {
                                                    public AttributeUsageAttribute(AttributeTargets validOn) { }
                                                    public bool AllowMultiple { get => false; set { } }
                                                    public bool Inherited { get => false; set { } }
                                                }
                                                public sealed class ThreadStaticAttribute : Attribute { }
                                            }
                                            """;

        var syntaxTree = CSharpSyntaxTree.ParseText(minimalCoreLibSource);
        var compilation = CSharpCompilation.Create(
            "System.Private.CoreLib",
            [syntaxTree],
            references: [],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var ms = new MemoryStream();
        EnsureCompilationSuccess(compilation.Emit(ms), "System.Private.CoreLib");

        return ms.ToArray();
    }

    #endregion
}