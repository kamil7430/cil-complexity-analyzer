using CilInjection.Core.Contexts;
using CilInjection.Core.Tests.Infrastructure.Compilers;
using CilInjection.Core.Tests.Infrastructure.Extensions;
using CilInjection.Core.Tests.Infrastructure.Loaders;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Tests.Integration;

[TestClass]
[TestCategory("Integration")]
public class MetadataContextIntegrationTests
{
    [TestMethod]
    public void IsPrivateCoreLib_OnRealRuntimeCoreLib_ReturnsTrue()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();

        var context = new MetadataContext(coreLib);

        Assert.IsTrue(context.IsPrivateCoreLib);
    }

    [TestMethod]
    public void IsPrivateCoreLib_OnRealSystemLinq_ReturnsFalse()
    {
        using var linqModule = RealRuntimeModuleLoader.LoadSystemLinq();

        var context = new MetadataContext(linqModule);

        Assert.IsFalse(context.IsPrivateCoreLib);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealSystemLinq_ReturnsNullAndLeavesModuleUnmodified()
    {
        using var linqModule = RealRuntimeModuleLoader.LoadSystemLinq();
        var context = new MetadataContext(linqModule);
        var templateType = TestTypeGenerator.GetValidCounterType();
        var initialTypeCount = linqModule.Types.Count;

        var result = context.TryAddTypeToCoreLib(templateType);

        Assert.IsNull(result);
        Assert.AreEqual(initialTypeCount, linqModule.Types.Count);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealCoreLib_WhenTemplateUsesExternalType_ThrowsAndLeavesModuleUnmodified()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var context = new MetadataContext(coreLib);
        var invalidTemplate = TestTypeGenerator.GetInvalidExternalType();
        var initialTypeCount = coreLib.Types.Count;

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            context.TryAddTypeToCoreLib(invalidTemplate));

        Assert.AreEqual(initialTypeCount, coreLib.Types.Count);
        Assert.AreEqual(0, coreLib.AssemblyReferences.Count);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealCoreLib_AfterRoundTrip_HasCleanIlOnlyHeaderAndZeroReferences()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var context = new MetadataContext(coreLib);
        var templateType = TestTypeGenerator.GetValidCounterType();

        context.TryAddTypeToCoreLib(templateType);
        using var reloadedCoreLib = coreLib.SaveAndReloadAsPureIL();

        Assert.AreEqual(0, reloadedCoreLib.AssemblyReferences.Count);
        Assert.IsTrue(reloadedCoreLib.Attributes.HasFlag(ModuleAttributes.ILOnly));
        Assert.IsFalse(reloadedCoreLib.Attributes.HasFlag(ModuleAttributes.StrongNameSigned));
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealCoreLib_AfterRoundTrip_PersistsClonedTypeWithLocalMetadata()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var context = new MetadataContext(coreLib);
        var templateType = TestTypeGenerator.GetValidCounterType();

        context.TryAddTypeToCoreLib(templateType);
        using var reloadedCoreLib = coreLib.SaveAndReloadAsPureIL();

        var reloadedType = reloadedCoreLib.GetType(templateType.Namespace, templateType.Name);
        Assert.IsNotNull(reloadedType);
        Assert.AreEqual("System.Object", reloadedType.BaseType.FullName);
        Assert.AreSame(reloadedCoreLib, reloadedType.BaseType.Scope);

        var reloadedField = reloadedType.Fields.SingleOrDefault(f => f.Name == nameof(ValidCounterTemplate.Counter));
        Assert.IsNotNull(reloadedField);
        Assert.IsTrue(reloadedField.IsPublic && reloadedField.IsStatic);
        Assert.AreEqual("System.Int64", reloadedField.FieldType.FullName);
        Assert.AreSame(reloadedCoreLib, reloadedField.FieldType.Scope);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealCoreLib_AfterRoundTrip_PreservesMethodBodiesAndFieldBindings()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var context = new MetadataContext(coreLib);
        var templateType = TestTypeGenerator.GetValidCounterType();

        context.TryAddTypeToCoreLib(templateType);
        using var reloadedCoreLib = coreLib.SaveAndReloadAsPureIL();

        var reloadedType = reloadedCoreLib.GetType(templateType.Namespace, templateType.Name);
        Assert.IsNotNull(reloadedType);

        var reloadedField = reloadedType.Fields.Single(f => f.Name == nameof(ValidCounterTemplate.Counter));
        var getMethod = reloadedType.Methods.Single(m => m.Name == nameof(ValidCounterTemplate.GetCounter));
        var resetMethod = reloadedType.Methods.Single(m => m.Name == nameof(ValidCounterTemplate.ResetCounter));

        var ldsfldOperand = getMethod.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldsfld).Operand;
        var stsfldOperand = resetMethod.Body.Instructions.Single(i => i.OpCode == OpCodes.Stsfld).Operand;

        Assert.AreSame(reloadedField, ldsfldOperand);
        Assert.AreSame(reloadedField, stsfldOperand);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_OnRealCoreLib_WithCustomName_AfterRoundTrip_PersistsUnderCustomFullName()
    {
        using var coreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var context = new MetadataContext(coreLib);
        var templateType = TestTypeGenerator.GetValidCounterType();

        context.TryAddTypeToCoreLib(
            templateType,
            targetNamespace: "System.Runtime",
            targetTypeName: "InjectedCounter");

        using var reloadedCoreLib = coreLib.SaveAndReloadAsPureIL();

        var reloadedType = reloadedCoreLib.GetType("System.Runtime", "InjectedCounter");
        Assert.IsNotNull(reloadedType);
        Assert.AreEqual("System.Runtime.InjectedCounter", reloadedType.FullName);
    }
}