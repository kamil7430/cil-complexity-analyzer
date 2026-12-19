using CilInjection.Core.Abstractions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace InstructionCounterCoreLib;

public class CoreLibInstructionCounterWeaver : BaseWeaver
{
    protected override void OnInjectType(IMetadataContext metadataContext)
    {
        ArgumentNullException.ThrowIfNull(metadataContext);

        metadataContext.TryAddTypeToCoreLib(
            CoreLibCounterMetadata.TemplateType,
            CoreLibCounterMetadata.TargetNamespace,
            CoreLibCounterMetadata.TargetTypeName);
    }

    protected override void OnInject(IMethodInjectionContext methodInjectionContext, IMetadataContext metadataContext)
    {
        ArgumentNullException.ThrowIfNull(methodInjectionContext);
        ArgumentNullException.ThrowIfNull(metadataContext);

        var counterFieldRef = ResolveCounterField(metadataContext);

        foreach (var instructionContext in methodInjectionContext.Contexts)
        {
            instructionContext.AddBefore(
            [
                Instruction.Create(OpCodes.Ldsfld, counterFieldRef),
                Instruction.Create(OpCodes.Ldc_I8, 1L),
                Instruction.Create(OpCodes.Add),
                Instruction.Create(OpCodes.Stsfld, counterFieldRef)
            ]);
        }
    }

    private static FieldReference ResolveCounterField(IMetadataContext metadataContext)
    {
        // Dla PrivateCoreLib, metoda TryAddTypeToCoreLib zwróci TypeDefinition z dodanym polem Counter. 
        var coreLibCounterType = metadataContext.TryAddTypeToCoreLib(
            CoreLibCounterMetadata.TemplateType,
            CoreLibCounterMetadata.TargetNamespace,
            CoreLibCounterMetadata.TargetTypeName);

        if (coreLibCounterType is not null)
        {
            return coreLibCounterType.Fields.First(f => f.Name == CoreLibCounterMetadata.FieldName);
        }

        // W każdym innym .dll importowanie referencji wskazującej na System.Private.CoreLib.
        return metadataContext.ImportField(CoreLibCounterMetadata.CounterFieldReference);
    }
}