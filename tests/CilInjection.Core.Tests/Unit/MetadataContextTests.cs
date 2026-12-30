using CilInjection.Core.Contexts;
using CilInjection.Core.Tests.Infrastructure.Compilers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CilInjection.Core.Tests.Unit;

[TestClass]
public class MetadataContextUnitTests
{
    [TestMethod]
    public void IsPrivateCoreLib_WhenModuleIsCoreLib_ReturnsTrue()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();

        var context = new MetadataContext(coreLibModule);

        Assert.IsTrue(context.IsPrivateCoreLib);
    }

    [TestMethod]
    public void IsPrivateCoreLib_WhenModuleIsRegularAssembly_ReturnsFalse()
    {
        using var module = TestAssemblyGenerator.CreateDefaultModule("SampleLibrary");

        var context = new MetadataContext(module);

        Assert.IsFalse(context.IsPrivateCoreLib);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_WhenTemplateTypeIsNull_ThrowsArgumentNullException()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var context = new MetadataContext(coreLibModule);

        Assert.ThrowsExactly<ArgumentNullException>(() =>
            context.TryAddTypeToCoreLib(null!));
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_WhenModuleIsNotCoreLib_ReturnsNullAndDoesNotModifyModule()
    {
        using var module = TestAssemblyGenerator.CreateDefaultModule("SampleLibrary");
        var context = new MetadataContext(module);
        var templateType = TestTypeGenerator.GetValidCounterType();
        var initialTypeCount = module.Types.Count;

        var result = context.TryAddTypeToCoreLib(templateType);

        Assert.IsNull(result);
        Assert.AreEqual(initialTypeCount, module.Types.Count);
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_WhenModuleIsCoreLib_RegistersAndReturnsType()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var context = new MetadataContext(coreLibModule);
        var templateType = TestTypeGenerator.GetValidCounterType();

        var result = context.TryAddTypeToCoreLib(templateType);

        Assert.IsNotNull(result);
        Assert.AreSame(result, coreLibModule.GetType(templateType.Namespace, templateType.Name));
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_WhenCalledTwice_IsIdempotentAndReturnsSameInstance()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var context = new MetadataContext(coreLibModule);
        var templateType = TestTypeGenerator.GetValidCounterType();

        var first = context.TryAddTypeToCoreLib(templateType);
        var second = context.TryAddTypeToCoreLib(templateType);

        Assert.IsNotNull(first);
        Assert.AreSame(first, second);
        Assert.AreEqual(1, coreLibModule.Types.Count(t => t.Name == templateType.Name));
    }

    [TestMethod]
    public void TryAddTypeToCoreLib_WithCustomNamespaceAndName_RegistersTypeUnderCustomFullName()
    {
        using var coreLibModule = TestAssemblyGenerator.CreateSyntheticCoreLibModule();
        var context = new MetadataContext(coreLibModule);
        var templateType = TestTypeGenerator.GetValidCounterType();

        var result = context.TryAddTypeToCoreLib(
            templateType,
            targetNamespace: "System.Runtime",
            targetTypeName: "InjectedCounter");

        Assert.IsNotNull(result);
        Assert.AreEqual("System.Runtime.InjectedCounter", result.FullName);
        Assert.AreSame(result, coreLibModule.GetType("System.Runtime", "InjectedCounter"));
    }
}