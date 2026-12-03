using CilInjection.Core.Tests.Infrastructure.Compilers;
using CilInjection.Core.Utils;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Tests.Unit.Utils;

[TestClass]
public class CoreLibTypeClonerUnitTests
{
    [TestMethod]
    public void CloneTypeIntoCoreLib_DoesNotAddAnyExternalAssemblyReferences()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var templateType = TestTypeGenerator.GetValidCounterType();

        CoreLibTypeCloner.CloneTypeIntoCoreLib(
            coreLibModule, templateType, templateType.Namespace!, templateType.Name);

        Assert.AreEqual(0, coreLibModule.AssemblyReferences.Count);
    }

    [TestMethod]
    public void CloneTypeIntoCoreLib_SetsBaseTypeToLocalSystemObject()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var templateType = TestTypeGenerator.GetValidCounterType();

        var clonedType = CoreLibTypeCloner.CloneTypeIntoCoreLib(
            coreLibModule, templateType, templateType.Namespace!, templateType.Name);

        Assert.AreEqual("System.Object", clonedType.BaseType.FullName);
        Assert.AreSame(coreLibModule, clonedType.BaseType.Scope);
    }

    [TestMethod]
    public void CloneTypeIntoCoreLib_ClonesFieldsWithLocalCoreLibTypes()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var templateType = TestTypeGenerator.GetValidCounterType();

        var clonedType = CoreLibTypeCloner.CloneTypeIntoCoreLib(
            coreLibModule, templateType, templateType.Namespace!, templateType.Name);

        var counterField = clonedType.Fields.SingleOrDefault(f => f.Name == nameof(ValidCounterTemplate.Counter));
        Assert.IsNotNull(counterField);
        Assert.AreEqual("System.Int64", counterField.FieldType.FullName);
        Assert.AreSame(coreLibModule, counterField.FieldType.Scope);
    }

    [TestMethod]
    public void CloneTypeIntoCoreLib_ClonesMethodsWithLocalReturnTypes()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var templateType = TestTypeGenerator.GetValidCounterType();

        var clonedType = CoreLibTypeCloner.CloneTypeIntoCoreLib(
            coreLibModule, templateType, templateType.Namespace!, templateType.Name);

        var getMethod = clonedType.Methods.SingleOrDefault(m => m.Name == nameof(ValidCounterTemplate.GetCounter));
        var resetMethod = clonedType.Methods.SingleOrDefault(m => m.Name == nameof(ValidCounterTemplate.ResetCounter));

        Assert.IsNotNull(getMethod);
        Assert.AreEqual("System.Int64", getMethod.ReturnType.FullName);
        Assert.AreSame(coreLibModule, getMethod.ReturnType.Scope);

        Assert.IsNotNull(resetMethod);
        Assert.AreEqual("System.Void", resetMethod.ReturnType.FullName);
        Assert.AreSame(coreLibModule, resetMethod.ReturnType.Scope);
    }

    [TestMethod]
    public void CloneTypeIntoCoreLib_RemapsFieldInstructionsToClonedLocalField()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var templateType = TestTypeGenerator.GetValidCounterType();

        var clonedType = CoreLibTypeCloner.CloneTypeIntoCoreLib(
            coreLibModule, templateType, templateType.Namespace!, templateType.Name);

        var counterField = clonedType.Fields.Single(f => f.Name == nameof(ValidCounterTemplate.Counter));
        var getMethod = clonedType.Methods.Single(m => m.Name == nameof(ValidCounterTemplate.GetCounter));
        var resetMethod = clonedType.Methods.Single(m => m.Name == nameof(ValidCounterTemplate.ResetCounter));

        var ldsfldOperand = getMethod.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldsfld).Operand;
        var stsfldOperand = resetMethod.Body.Instructions.Single(i => i.OpCode == OpCodes.Stsfld).Operand;

        Assert.AreSame(counterField, ldsfldOperand);
        Assert.AreSame(counterField, stsfldOperand);
    }

    [TestMethod]
    public void CloneTypeIntoCoreLib_WhenTemplateUsesExternalType_ThrowsAndLeavesModuleUnmodified()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var invalidTemplate = TestTypeGenerator.GetInvalidExternalType();
        var initialTypeCount = coreLibModule.Types.Count;

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            CoreLibTypeCloner.CloneTypeIntoCoreLib(
                coreLibModule, invalidTemplate, invalidTemplate.Namespace!, invalidTemplate.Name));

        Assert.AreEqual(initialTypeCount, coreLibModule.Types.Count);
        Assert.AreEqual(0, coreLibModule.AssemblyReferences.Count);
    }
}