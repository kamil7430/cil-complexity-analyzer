using Microsoft.VisualStudio.TestTools.UnitTesting;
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
    
    public static MethodDefinition GetMethod(
        this ModuleDefinition module,
        string typeNamespace,
        string typeName,
        string methodName)
    {
        ArgumentNullException.ThrowIfNull(module);

        var type = module.GetType(typeNamespace, typeName)
                   ?? throw new AssertFailedException($"Nie znaleziono typu {typeNamespace}.{typeName}.");

        return type.Methods.SingleOrDefault(m => m.Name == methodName && m.HasBody)
               ?? throw new AssertFailedException(
                   $"Nie znaleziono metody z ciałem '{methodName}' w typie {typeNamespace}.{typeName}.");
    }
}