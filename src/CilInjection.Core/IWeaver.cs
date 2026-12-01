using Mono.Cecil;

namespace CilInjection.Core;

public interface IWeaver
{
    void Inject(ModuleDefinition module);
}
