using System.Reflection.PortableExecutable;
using InstructionCounterCoreLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Mono.Cecil;

namespace CilInjection.Core.Tests.Integration;

[TestClass]
public class CoreLibHeaderDiagnostics
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Describe_OriginalAndInstrumentedCoreLibHeaders()
    {
        var original = typeof(object).Assembly.Location;
        var instrumented = Path.Combine(Path.GetTempPath(), $"CoreLibDiag_{Guid.NewGuid():N}.dll");

        var manager = new CilInjectionManager(new CoreLibCounterStrategy());
        using (var ms = new MemoryStream(File.ReadAllBytes(original)))
        using (var module = ModuleDefinition.ReadModule(ms))
        {
            manager.Transform(module);
            module.Attributes |= ModuleAttributes.ILOnly;
            module.Attributes &= ~ModuleAttributes.StrongNameSigned;
            module.Write(instrumented);
        }

        TestContext.WriteLine(Describe("ORYGINAL", original));
        TestContext.WriteLine(Describe("ZINSTRUMENTOWANY", instrumented));
    }

    private static string Describe(string label, string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var h = pe.PEHeaders;
        return $"{label}: rozmiar={new FileInfo(path).Length:N0}, Machine=0x{(ushort)h.CoffHeader.Machine:X4}, " +
               $"Magic={h.PEHeader!.Magic}, CorFlags={h.CorHeader!.Flags}, " +
               $"R2R={h.CorHeader.ManagedNativeHeaderDirectory.Size > 0}, " +
               $"Sekcje={string.Join(",", h.SectionHeaders.Select(s => s.Name))}";
    }
}