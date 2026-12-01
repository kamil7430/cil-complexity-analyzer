using System.Runtime.Loader;
using CilInjecting.Tests.Infrastructure.Compilers;
using CilInjection.Core;
using CilInjection.Core.Abstractions;
using CilInjection.Tests.Infrastructure.Fakes;

namespace CilInjection.Tests.Infrastructure.Fixtures;

/// <summary>
/// Środowisko pomocnicze dla testów silnika InjectionPipeline.
/// Odpowiada za cykl życia AssemblyLoadContext, dynamiczną kompilację bibliotek C# oraz automatyczne czyszczenie plików .dll z dysku.
/// </summary>
public sealed class ManagerTestEnvironment : IDisposable
{
    private readonly List<string> _tempFilePaths = new();
    private bool _disposed;

    public AssemblyLoadContext Alc { get; }

    public ManagerTestEnvironment(string contextName = "ManagerTestALC")
    {
        Alc = new AssemblyLoadContext($"{contextName}_{Guid.NewGuid():N}", isCollectible: true);
    }
    
    /// <summary>
    /// Kompiluje podany kod C# wyłącznie w pamięci RAM i zwraca bajty wygenerowanej biblioteki .dll.
    /// </summary>
    public byte[] CreateAssemblyBytes(string sourceCode, string assemblyName = "DynamicTestAssembly")
    {
        return TestAssemblyGenerator.CompileToBytes(sourceCode, assemblyName);
    }

    /// <summary>
    /// Generuje domyślne bajty biblioteki .dll z prostą klasą kontenera bezpośrednio w pamięci RAM.
    /// </summary>
    public byte[] CreateDefaultAssemblyBytes(string? assemblyName = null)
    {
        return TestAssemblyGenerator.CreateDefaultBytes(assemblyName);
    }

    /// <summary>
    /// Tworzy atrape strategii opartą o podany typ markerowy.
    /// </summary>
    public FakeStrategyWithRuntime CreateStrategy(byte[] dllBytes)
    {
        return new FakeStrategyWithRuntime(dllBytes, new FakeWeaver());
    }

    /// <summary>
    /// Tworzy instancję InjectionPipeline ze wskazanymi strategiami.
    /// </summary>
    public CilInjectionManager CreatePipeline(params Core.Abstractions.IInjectionStrategy[] strategies)
    {
        return new CilInjectionManager(strategies);
    }

    public void Dispose()
    {
        if (_disposed) return;

        Alc.Unload();

        foreach (var filePath in _tempFilePaths)
        {
            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                }
                catch
                {
                    // ewentualna blokady I/O systemu operacyjnego
                }
            }
        }

        _disposed = true;
    }
    
    
    /*/// <summary>
    /// Kompiluje kod C# do pliku tymczasowego na dysku i rejestruje go do automatycznego usunięcia po zakończeniu testu.
    /// </summary>
    public Type CreateDynamicRuntime(string sourceCode, string assemblyName, string typeName)
    {
        var (markerType, filePath) = TestAssemblyGenerator.CompileToTempDll(sourceCode, typeName, assemblyName);
        _tempFilePaths.Add(filePath);
        return markerType;
    }

    /// <summary>
    /// Generuje prosty, domyślny runtime C# gdy test wymaga jedynie sprawnej biblioteki .dll bez własnej logiki.
    /// </summary>
    public Type CreateDefaultDynamicRuntime(string? assemblyName = null)
    {
        var (markerType, filePath) = TestAssemblyGenerator.CreateDefaultTempDll(assemblyName, typeName);
        _tempFilePaths.Add(filePath);
        return markerType;
    }*/
}