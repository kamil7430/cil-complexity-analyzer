namespace CilInjection.Cli;

public sealed record CliOptions(
    string TargetPath,
    bool Recursive,
    bool CreateBackup)
{
    public static bool TryParse(string[] args, out CliOptions? options, out string? error)
    {
        options = null;
        error = null;

        if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
        {
            return false;
        }

        string? targetPath = null;
        var recursive = false;
        var createBackup = false;

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "-r":
                case "--recursive":
                    recursive = true;
                    break;
                case "-b":
                case "--backup":
                    createBackup = true;
                    break;
                default:
                    if (arg.StartsWith('-'))
                    {
                        error = $"Nieznana opcja: '{arg}'.";
                        return false;
                    }

                    if (targetPath is not null)
                    {
                        error = $"Podano zbyt wiele ścieżek: '{targetPath}' oraz '{arg}'.";
                        return false;
                    }

                    targetPath = Path.GetFullPath(arg);
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            error = "Nie podano ścieżki do pliku ani folderu.";
            return false;
        }

        if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
        {
            error = $"Ścieżka nie istnieje: '{targetPath}'.";
            return false;
        }

        options = new CliOptions(targetPath, recursive, createBackup);
        return true;
    }

    public static void PrintUsage()
    {
        Console.WriteLine("Użycie:");
        Console.WriteLine("  CilInjection.Cli <ścieżka_pliku_lub_folderu> [opcje]");
        Console.WriteLine();
        Console.WriteLine("Opcje:");
        Console.WriteLine("  -r, --recursive   Przeszukuje podkatalogi (dla ścieżki folderu).");
        Console.WriteLine("  -b, --backup      Tworzy kopię zapasową *.dll.bak przed modyfikacją.");
        Console.WriteLine("  -h, --help        Wyświetla tę pomoc.");
    }
}