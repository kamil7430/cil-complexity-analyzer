using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Tests.Infrastructure.Extensions;

public static class MethodDefinitionExtensions
{
    public static int CountInjectedCounterSequences(
        this MethodDefinition method,
        FieldReference counterField)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(counterField);

        if (!method.HasBody) return 0;
        
        var instructions = method.Body.Instructions;
        
        var count = 0;

        for (var i = 0; i <= instructions.Count - 4; i++)
        {
            if (instructions[i].OpCode == OpCodes.Ldsfld &&
                ReferenceEquals(instructions[i].Operand, counterField) &&
                instructions[i + 1].OpCode == OpCodes.Ldc_I8 &&
                instructions[i + 1].Operand is 1L &&
                instructions[i + 2].OpCode == OpCodes.Add &&
                instructions[i + 3].OpCode == OpCodes.Stsfld &&
                ReferenceEquals(instructions[i + 3].Operand, counterField))
            {
                count++;
                i += 3;
            }
        }

        return count;
    }
}
