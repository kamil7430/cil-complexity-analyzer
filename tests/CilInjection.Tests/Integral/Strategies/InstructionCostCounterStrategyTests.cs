using CilInjection.Core;
using CilInjection.Tests.Assertions;
using CilInjection.Tests.Infrastructure.Extensions;
using CilInjection.Tests.Infrastructure.Fixtures;
using CilInjection.Tests.Infrastructure.Loaders;
using CilInstructionCounter.Provider.Base;
using CilInstructionCounter.Provider.InstructionCounter;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CilInjection.Tests.Integral.Strategies;

[TestClass]
public class InstructionCostCounterStrategyTests
{
    private ManagerTestEnvironment _env = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        _env = new ManagerTestEnvironment();
    }

    [TestCleanup]
    public void TestCleanup()
    {
        _env.Dispose();
    }

    [TestMethod]
    public void Should_LoadDynamicRuntime_IntoAssemblyLoadContext()
    {
        // Arrange
        var instructionCounterStrategy = new InstructionCounterStrategy();
        var manager = new CilInjectionManager(instructionCounterStrategy);
        var assemblyName = instructionCounterStrategy.GetMappedFullName(CounterMetadata.ResourceName);

        // Act
        manager.LoadRuntimesInto(_env.Alc);

        // Assert
        _env.Alc.ShouldHaveLoadedAssembly(assemblyName);
    }

    [TestMethod]
    public void ShouldLoadTwoDifferentAssemblies_WhenStrategyIsLoadedTwice()
    {
        // Arrange
        var instructionCounterStrategy1 = new InstructionCounterStrategy();
        var instructionCounterStrategy2 = new InstructionCounterStrategy();
        var manager = new CilInjectionManager(instructionCounterStrategy1, instructionCounterStrategy2);
        var assemblyName1 = instructionCounterStrategy1.GetMappedFullName(CounterMetadata.ResourceName);
        var assemblyName2 = instructionCounterStrategy2.GetMappedFullName(CounterMetadata.ResourceName);

        // Act
        manager.LoadRuntimesInto(_env.Alc);

        // Assert
        _env.Alc.ShouldHaveLoadedAssembly(assemblyName1);
        _env.Alc.ShouldHaveLoadedAssembly(assemblyName2);
    }

    [DataTestMethod]
    // Format: [DataRow(Ścieżka, PełnaNazwaKlasy, NazwaMetody, OczekiwanyWynik, OczekiwanaLiczbaInstrukcji, ArgumentyDoMetody...)]
    [DataRow("Basic/SimpleCalculator.cs", "TestTargets.Basic.SimpleCalculator", "Add", 5, 12, 2, 3)]
    [DataRow("Basic/SimpleCalculator.cs", "TestTargets.Basic.SimpleCalculator", "Subtract", 5, 12, 10, 5)]
    [DataRow("Basic/SimpleCalculator.cs", "TestTargets.Basic.SimpleCalculator", "Multiply", 6, 12, 2, 3)]
    [DataRow("Basic/SimpleCalculator.cs", "TestTargets.Basic.SimpleCalculator", "ComputeExpression", 20, 14, 2, 3, 4)]
    public void InstructionCounter_ShouldCountInstructions_ForVariousMethods(
        string relativeFilePath,
        string fullTypeName,
        string methodName,
        object expectedResult,
        int expectedInstructionCount,
        params object[] methodArguments)
    {
        // Arrange
        using var module = TestTargetLoader.CompileSourceToModule(relativeFilePath);

        var instructionCounterStrategy = new InstructionCounterStrategy();
        var manager = new CilInjectionManager(instructionCounterStrategy);

        // Act 
        manager.Transform(module);
        manager.LoadRuntimesInto(_env.Alc);

        var handle = instructionCounterStrategy.CreateHandle(_env.Alc);
        handle.ResetCounter();
        
        var actualResult = module.ExecuteMethod(_env.Alc, fullTypeName, methodName, methodArguments);

        // Assert
        Assert.AreEqual(expectedResult, actualResult,
            $"Nieprawidłowy wynik dla {fullTypeName}.{methodName}. Oczekiwano: {expectedResult}, Otrzymano: {actualResult}");

        var instructionCount = handle.GetCounter();
        Assert.AreEqual(expectedInstructionCount, instructionCount,
            $"Licznik instrukcji dla {fullTypeName}.{methodName} jest nieprawidłowy. Oczekiwano: {expectedInstructionCount}, Otrzymano: {instructionCount}");
    }
}