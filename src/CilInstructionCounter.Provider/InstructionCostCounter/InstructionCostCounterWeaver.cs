using CilInjection.Core.Abstractions;
using CilInstructionCounter.Provider.Base;

namespace CilInstructionCounter.Provider.InstructionCostCounter;

public class InstructionCostCounterWeaver : BaseCounterWeaver
{
    protected override void OnInject(IMethodInjectionContext methodInjectionContext, IMetadataContext metadataContext)
    {
        ArgumentNullException.ThrowIfNull(methodInjectionContext);
        ArgumentNullException.ThrowIfNull(metadataContext);

        var counterFieldRef = metadataContext.ImportField(CounterFieldInfo);

        foreach (var instructionContext in methodInjectionContext.Contexts)
        {
            var instructionsToInject = CostInjectionBuilder.BuildIncrementInstructions(instructionContext.Target, counterFieldRef);
            
            instructionContext.AddBefore(instructionsToInject);
        }
    }
}