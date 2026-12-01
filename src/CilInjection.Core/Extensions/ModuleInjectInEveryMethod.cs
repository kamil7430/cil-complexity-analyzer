using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Extensions;

public static class ModuleInjectInEveryMethod
{
    /// <summary>
    /// Przechodzi po wszystkich typach i metodach w module i wstrzykuje instrukcje na poziomie CIL.
    /// </summary>
    public static void InjectInEveryMethodAtInstructionLevel(
        this ModuleDefinition module,
        Func<ILProcessor, Instruction, IEnumerable<Instruction>> instructionFactory)
    {
        ArgumentNullException.ThrowIfNull(module);

        foreach (var type in module.GetTypes())
        {
            if (type.IsInterface) continue;

            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;

                method.InjectAtInstructionLevel(instructionFactory);
            }
        }
    }
}