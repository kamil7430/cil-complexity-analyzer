using CilInjection.Core.Tests.Infrastructure.Extensions;
using CilInjection.Core.Tests.Infrastructure.Loaders;
using InstructionCounterCoreLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CilInjection.Core.Tests.Integration;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public class InstructionCounterCoreLibIntegrationTests
{
    private static ModuleDefinition _originalCoreLib = null!;
    private static ModuleDefinition _reloadedCoreLib = null!;
    private static TypeDefinition _counterType = null!;
    private static FieldDefinition _counterField = null!;
    private static MethodDefinition _resetCounterMethod = null!;
    private static MethodDefinition _getCounterMethod = null!;

    [ClassInitialize]
    public static void ClassInit(TestContext _)
    {
        _originalCoreLib = RealRuntimeModuleLoader.LoadCoreLib();

        using var workingCoreLib = RealRuntimeModuleLoader.LoadCoreLib();
        var strategy = new CoreLibCounterStrategy();
        var manager = new CilInjectionManager(strategy);

        // Ten krok jednocześnie sprawdza, czy Transform + serializacja kilkudziesięciu tysięcy
        // zmodyfikowanych metod w Mono.Cecil nie rzucają wyjątków (np. przepełnienie krótkich skoków).
        manager.Transform(workingCoreLib);
        _reloadedCoreLib = workingCoreLib.SaveAndReloadAsPureIL();

        _counterType = _reloadedCoreLib.GetType(
            CoreLibCounterMetadata.TargetNamespace,
            CoreLibCounterMetadata.TargetTypeName)
            ?? throw new AssertFailedException("Wstrzyknięty typ licznika nie istnieje po round-tripie.");

        _counterField = _counterType.Fields.Single(f => f.Name == CoreLibCounterMetadata.FieldName);
        _resetCounterMethod = _counterType.Methods.Single(m => m.Name == CoreLibCounterMetadata.ResetCounterMethodName);
        _getCounterMethod = _counterType.Methods.Single(m => m.Name == CoreLibCounterMetadata.GetCounterMethodName);
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        _reloadedCoreLib?.Dispose();
        _originalCoreLib?.Dispose();
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_PreservesZeroExternalReferencesAndIlOnlyHeader()
    {
        Assert.AreEqual(0, _reloadedCoreLib.AssemblyReferences.Count);
        Assert.IsTrue(_reloadedCoreLib.Attributes.HasFlag(ModuleAttributes.ILOnly));
        Assert.IsFalse(_reloadedCoreLib.Attributes.HasFlag(ModuleAttributes.StrongNameSigned));
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_InjectsCounterSequenceIntoExistingMethod()
    {
        var originalMethod = _originalCoreLib.GetMethod("System", "String", "IsNullOrEmpty");
        var instrumentedMethod = _reloadedCoreLib.GetMethod("System", "String", "IsNullOrEmpty");

        var originalCount = originalMethod.Body.Instructions.Count;
        var instrumentedInstructions = instrumentedMethod.Body.Instructions;

        Assert.IsTrue(
            instrumentedInstructions.Count > originalCount,
            $"Zainstrumentowana metoda powinna zawierać więcej instrukcji niż oryginał (było: {originalCount}, jest: {instrumentedInstructions.Count}).");

        var sequenceCount = instrumentedMethod.CountInjectedCounterSequences(_counterField);
        Assert.AreEqual(
            originalCount,
            sequenceCount,
            "Każda oryginalna instrukcja powinna otrzymać dokładnie jedną 4-instrukcyjną sekwencję licznika.");
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_BindsAllInjectedFieldReferencesToLocalFieldDefinition()
    {
        var sampleType = _reloadedCoreLib.GetType("System", "Math")!;
        var referencesChecked = 0;

        foreach (var method in sampleType.Methods.Where(m => m.HasBody))
        {
            foreach (var instr in method.Body.Instructions)
            {
                if (instr.Operand is FieldReference fieldRef &&
                    fieldRef.Name == _counterField.Name &&
                    fieldRef.DeclaringType.FullName == _counterType.FullName)
                {
                    referencesChecked++;
                    Assert.AreSame(
                        _counterField,
                        fieldRef,
                        $"Metoda {method.FullName} odwołuje się do licznika przez zewnętrzny FieldReference zamiast lokalnego FieldDefinition.");
                }
            }
        }

        Assert.IsTrue(referencesChecked > 0, "Nie znaleziono żadnych wstrzykniętych odwołań do pola licznika w System.Math.");
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_DoesNotInstrumentInjectedCounterTypeItself()
    {
        Assert.AreEqual(
            0,
            _getCounterMethod.CountInjectedCounterSequences(_counterField),
            "Metoda GetCounter nie powinna zliczać własnego wywołania.");

        Assert.AreEqual(
            0,
            _resetCounterMethod.CountInjectedCounterSequences(_counterField),
            "Metoda ResetCounter nie powinna podbijać licznika po jego wyzerowaniu.");
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_DoesNotSplitPrefixInstructionsFromTheirTargets()
    {
        var candidateTypes = new[]
        {
            _reloadedCoreLib.GetType("System.Collections.Generic", "EqualityComparer`1")!,
            _reloadedCoreLib.GetType("System.Collections.Generic", "List`1")!,
            _reloadedCoreLib.GetType("System", "String")!
        };

        var prefixesChecked = 0;

        foreach (var type in candidateTypes)
        {
            foreach (var method in type.Methods.Where(m => m.HasBody))
            {
                foreach (var instr in method.Body.Instructions)
                {
                    if (instr.OpCode.OpCodeType != OpCodeType.Prefix)
                    {
                        continue;
                    }

                    prefixesChecked++;
                    Assert.IsNotNull(instr.Next, $"Prefiks {instr.OpCode} w {method.FullName} nie ma kolejnej instrukcji.");

                    var nextIsCounterInjection =
                        instr.Next.OpCode == OpCodes.Ldsfld &&
                        ReferenceEquals(instr.Next.Operand, _counterField);

                    Assert.IsFalse(
                        nextIsCounterInjection,
                        $"Wstrzyknięto licznik pomiędzy prefiks '{instr.OpCode}' a jego docelową instrukcję w metodzie {method.FullName}.");
                }
            }
        }

        Assert.IsTrue(prefixesChecked > 0, "Nie znaleziono żadnych instrukcji prefiksowych do weryfikacji.");
    }

    [TestMethod]
    public void Transform_OnRealCoreLib_PreservesValidBranchTargetsAndExceptionHandlers()
    {
        var candidateTypes = new[]
        {
            _reloadedCoreLib.GetType("System", "String")!,
            _reloadedCoreLib.GetType("System.IO", "Stream")!,
            _reloadedCoreLib.GetType("System.Threading", "Monitor")!
        };

        var branchesChecked = 0;
        var handlersChecked = 0;

        foreach (var type in candidateTypes)
        {
            foreach (var method in type.Methods.Where(m => m.HasBody))
            {
                var validInstructions = new HashSet<Instruction>(method.Body.Instructions);

                foreach (var instr in method.Body.Instructions)
                {
                    if (instr.Operand is Instruction target)
                    {
                        branchesChecked++;
                        Assert.IsTrue(
                            validInstructions.Contains(target),
                            $"Skok w {method.FullName} wskazuje na osieroconą instrukcję.");
                    }
                    else if (instr.Operand is Instruction[] switchTargets)
                    {
                        branchesChecked += switchTargets.Length;
                        foreach (var switchTarget in switchTargets)
                        {
                            Assert.IsTrue(
                                validInstructions.Contains(switchTarget),
                                $"Instrukcja switch w {method.FullName} wskazuje na osieroconą instrukcję.");
                        }
                    }
                }

                foreach (var handler in method.Body.ExceptionHandlers)
                {
                    handlersChecked++;
                    Assert.IsTrue(validInstructions.Contains(handler.TryStart), $"Nieprawidłowy TryStart w {method.FullName}.");
                    Assert.IsTrue(validInstructions.Contains(handler.HandlerStart), $"Nieprawidłowy HandlerStart w {method.FullName}.");

                    if (handler.TryEnd is not null)
                        Assert.IsTrue(validInstructions.Contains(handler.TryEnd), $"Nieprawidłowy TryEnd w {method.FullName}.");
                    if (handler.HandlerEnd is not null)
                        Assert.IsTrue(validInstructions.Contains(handler.HandlerEnd), $"Nieprawidłowy HandlerEnd w {method.FullName}.");
                    if (handler.FilterStart is not null)
                        Assert.IsTrue(validInstructions.Contains(handler.FilterStart), $"Nieprawidłowy FilterStart w {method.FullName}.");
                }
            }
        }

        Assert.IsTrue(branchesChecked > 0, "Nie zweryfikowano żadnego skoku.");
        Assert.IsTrue(handlersChecked > 0, "Nie zweryfikowano żadnego bloku try/catch/finally.");
    }
}