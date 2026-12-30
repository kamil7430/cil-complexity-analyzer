using CilInjection.Core;
using Mono.Cecil;

namespace CilInjection.Cli;

public enum FileStatus
{
    Instrumented,
    SkippedNative,
    Failed
}

public sealed record FileResult(string FilePath, FileStatus Status, string? Message = null);

public sealed class AssemblyInstrumenter(CilInjectionManager manager)
{
    private readonly CilInjectionManager _manager = manager ?? throw new ArgumentNullException(nameof(manager));

    public IReadOnlyList<FileResult> InstrumentPath(CliOptions options)
    {
        var files = CollectTargetFiles(options);
        var results = new List<FileResult>(files.Count);

        foreach (var file in files)
        {
            var result = InstrumentSingleFile(file, options.CreateBackup);
            results.Add(result);
            LogResult(result, options.TargetPath);
        }

        return results;
    }

    private static List<string> CollectTargetFiles(CliOptions options)
    {
        if (File.Exists(options.TargetPath))
        {
            return [options.TargetPath];
        }

        var searchOption = options.Recursive
            ? SearchOption.AllDirectories
            : SearchOption.TopDirectoryOnly;

        return Directory
            .EnumerateFiles(options.TargetPath, "*.dll", searchOption)
            .ToList();
    }

    private FileResult InstrumentSingleFile(string dllPath, bool createBackup)
    {
        var tempPath = $"{dllPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            var originalBytes = File.ReadAllBytes(dllPath);
            var directory = Path.GetDirectoryName(dllPath)!;

            using (var resolver = new DefaultAssemblyResolver())
            {
                resolver.AddSearchDirectory(directory);

                var readerParams = new ReaderParameters
                {
                    AssemblyResolver = resolver
                };

                using var ms = new MemoryStream(originalBytes, writable: false);
                using var module = ModuleDefinition.ReadModule(ms, readerParams);

                _manager.Transform(module);

                module.Architecture = TargetArchitecture.I386;
                module.Attributes |= ModuleAttributes.ILOnly;
                module.Attributes &= ~(ModuleAttributes.StrongNameSigned
                                       | ModuleAttributes.ILLibrary
                                       | ModuleAttributes.Required32Bit
                                       | ModuleAttributes.Preferred32Bit);

                module.Write(tempPath);
            }

            if (createBackup)
            {
                var backupPath = dllPath + ".bak";
                if (!File.Exists(backupPath))
                {
                    File.WriteAllBytes(backupPath, originalBytes);
                }
            }

            File.Move(tempPath, dllPath, overwrite: true);
            return new FileResult(dllPath, FileStatus.Instrumented);
        }
        catch (BadImageFormatException)
        {
            return new FileResult(dllPath, FileStatus.SkippedNative, "Biblioteka natywna (brak metadanych .NET)");
        }
        catch (Exception ex)
        {
            return new FileResult(dllPath, FileStatus.Failed, $"{ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* ignoruj błąd sprzątania */ }
            }
        }
    }

    private static void LogResult(FileResult result, string rootPath)
    {
        var displayName = Directory.Exists(rootPath)
            ? Path.GetRelativePath(rootPath, result.FilePath)
            : Path.GetFileName(result.FilePath);

        switch (result.Status)
        {
            case FileStatus.Instrumented:
                Console.WriteLine($"[OK]   {displayName}");
                break;
            case FileStatus.SkippedNative:
                Console.WriteLine($"[SKIP] {displayName} ({result.Message})");
                break;
            case FileStatus.Failed:
                Console.Error.WriteLine($"[ERR]  {displayName} -> {result.Message}");
                break;
        }
    }
}