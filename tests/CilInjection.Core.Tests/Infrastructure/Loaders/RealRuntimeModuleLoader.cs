using System.Collections.Concurrent;
using Mono.Cecil;

namespace CilInjection.Core.Tests.Infrastructure.Loaders;

public static class RealRuntimeModuleLoader
{
    private static readonly ConcurrentDictionary<string, byte[]> AssemblyBytesCache = new(StringComparer.Ordinal);

    public static ModuleDefinition LoadCoreLib() =>
        LoadFromAssemblyOf(typeof(object));

    public static ModuleDefinition LoadSystemLinq() =>
        LoadFromAssemblyOf(typeof(Enumerable));

    public static ModuleDefinition LoadFromAssemblyOf(Type markerType)
    {
        ArgumentNullException.ThrowIfNull(markerType);

        var location = markerType.Assembly.Location;
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new InvalidOperationException(
                $"Brak fizycznej ścieżki na dysku dla assembly typu '{markerType.FullName}'.");
        }

        var bytes = AssemblyBytesCache.GetOrAdd(location, File.ReadAllBytes);

        var ms = new MemoryStream(bytes, writable: false);
        return ModuleDefinition.ReadModule(ms, new ReaderParameters { InMemory = true });
    }
}