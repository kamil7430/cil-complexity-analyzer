using System.Runtime.Loader;
using CilInjection.Core.Abstractions;

namespace CilInjection.Core.Utils;

internal class StrategyRuntimeLoader
{
    public void LoadInto(AssemblyLoadContext alc, IEnumerable<IEngineStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(alc);

        foreach (var strategy in strategies)
        {
            strategy.LoadRuntime(alc);
        }
    }
}