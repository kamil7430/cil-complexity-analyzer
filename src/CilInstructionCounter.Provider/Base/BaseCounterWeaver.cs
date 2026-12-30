using CilInjection.Core.Abstractions;
using Mono.Cecil;

namespace CilInstructionCounter.Provider.Base;

public interface ICounterWeaver : IWeaver
{
    ICounterWeaver Initialize(FieldReference counterFieldInfo);
}

public abstract class BaseCounterWeaver : BaseWeaver, ICounterWeaver
{
    private FieldReference? _counterFieldReference;

    protected FieldReference CounterFieldInfo => 
        _counterFieldReference ?? throw new InvalidOperationException("Weaver not initialized.");
    
    public ICounterWeaver Initialize(FieldReference counterFieldInfo)
    {
        ArgumentNullException.ThrowIfNull(counterFieldInfo);
        _counterFieldReference = counterFieldInfo;
        return this;
    }
}