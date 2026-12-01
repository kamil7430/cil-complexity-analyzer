using CilInjection.Core.Abstractions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Contexts;

internal class MethodTransformationContext : IMethodTransformationContext
{
    private readonly Dictionary<Instruction, InstructionTransformationContext> _mutations;

    public IReadOnlyList<InstructionTransformationContext> Mutations { get; }

    public MethodTransformationContext(MethodDefinition method)
    {
        _mutations = method.Body.Instructions
            .ToDictionary(inst => inst, inst => new InstructionTransformationContext());
            
        Mutations = _mutations.Values.ToList();
    }
}