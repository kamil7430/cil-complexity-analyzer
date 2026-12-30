using CilInstructionCounter.RunTime;

namespace CilInstructionCounter.Provider.Base;

internal static class CounterMetadata
{
    public static readonly string ResourceName = "CilInstructionCounter.RunTime";
    public static readonly string TypeName = typeof(GlobalCounterContainer).FullName!;
    public static readonly string FieldName = nameof(GlobalCounterContainer.InstructionCounter);
    public static readonly string GetMethodName = nameof(GlobalCounterContainer.GetCounter);
    public static readonly string ResetMethodName = nameof(GlobalCounterContainer.ResetCounter);
} 