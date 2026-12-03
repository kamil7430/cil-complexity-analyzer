using Mono.Cecil;

namespace CilInjection.Core.Tests.Infrastructure.Extensions;

public static class ModuleDefinitionExtensions
{
    public static ModuleDefinition SaveAndReloadAsPureIL(this ModuleDefinition module)
    {
        ArgumentNullException.ThrowIfNull(module);

        module.Attributes |= ModuleAttributes.ILOnly;
        module.Attributes &= ~ModuleAttributes.StrongNameSigned;

        var buffer = new MemoryStream();
        module.Write(buffer);
        buffer.Position = 0;

        return ModuleDefinition.ReadModule(buffer, new ReaderParameters { InMemory = true });
    }
}