using CilInjection.Core.Abstractions;

namespace InstructionCounterCoreLib;

public class CoreLibCounterStrategy : BaseInjectionStrategy
{
    public CoreLibCounterStrategy() : base(new CoreLibInstructionCounterWeaver())
    {
    }
}