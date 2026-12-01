using CilInstructionCounter.Provider.Base;

namespace CilInstructionCounter.Provider.InstructionCounter;

public class InstructionCounterStrategy() : BaseCounterStrategy(new InstructionCounterWeaver())
{
}