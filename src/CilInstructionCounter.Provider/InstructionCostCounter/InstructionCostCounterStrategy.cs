using CilInstructionCounter.Provider.Base;

namespace CilInstructionCounter.Provider.InstructionCostCounter;

public class InstructionCostCounterStrategy() : BaseCounterStrategy(new InstructionCostCounterWeaver())
{
}