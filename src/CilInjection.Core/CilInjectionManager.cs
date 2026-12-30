using System.Runtime.Loader;
using CilInjection.Core.Abstractions;
using CilInjection.Core.Utils;
using Mono.Cecil;

namespace CilInjection.Core;

public class CilInjectionManager
{
    private readonly List<IEngineStrategy> _strategies = new();
    private readonly IlProcessor _processor = new();
    private readonly StrategyRuntimeLoader _runtimeLoader = new();
    
    public CilInjectionManager(params IEnumerable<Abstractions.IInjectionStrategy> strategies)
    {
        AddStrategies(strategies);
    }
    
    public CilInjectionManager AddStrategy(Abstractions.IInjectionStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        var engineStrategy = strategy.Engine;
        _strategies.Add(engineStrategy);
        return this;
    }

    public CilInjectionManager AddStrategies(params IEnumerable<Abstractions.IInjectionStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        foreach (var strategy in strategies)
        {
            AddStrategy(strategy);
        }
        return this;
    }

    public byte[] Transform(byte[] assemblyBytes)
    {
        if (_strategies.Count == 0)
            return assemblyBytes;

        using var inputStream = new MemoryStream(assemblyBytes);
        using var module = ModuleDefinition.ReadModule(inputStream);

        Transform(module);

        using var outputStream = new MemoryStream();
        module.Write(outputStream);
        return outputStream.ToArray();
    }
    
    public ModuleDefinition Transform(ModuleDefinition module)
    {
        if (_strategies.Count == 0)
            return module;

        _processor.ProcessMethod(module, _strategies);
        NormalizeAsPureIl(module);

        return module;
    }
    
    private static void NormalizeAsPureIl(ModuleDefinition module)
    {
        module.Architecture = TargetArchitecture.I386;
        module.Attributes |= ModuleAttributes.ILOnly;
        module.Attributes &= ~(ModuleAttributes.StrongNameSigned
                               | ModuleAttributes.ILLibrary
                               | ModuleAttributes.Required32Bit
                               | ModuleAttributes.Preferred32Bit);
    }

    /// <summary>
    /// Ładuje biblioteki RunTime wszystkich zarejestrowanych strategii do podanego kontekstu piaskownicy.
    /// </summary>
    public void LoadRuntimesInto(AssemblyLoadContext alc)
    {
        _runtimeLoader.LoadInto(alc, _strategies);
    }
}