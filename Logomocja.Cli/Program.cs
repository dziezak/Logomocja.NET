using System.Text;
using Logomocja.Core;
using Logomocja.Runtime;

namespace Logomocja.Cli;

internal static class Program
{
    private const int ExitSuccess = 0;
    private const int ExitProgramError = 1;
    private const int ExitIoError = 2;
    private const int ExitInternalError = 3;

    private static int Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            return Run(args, Console.In, Console.Out, Console.Error);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Błąd wewnętrzny: {ex.Message}");
            return ExitInternalError;
        }
    }

    // Całe działanie CLI bez odwołań do Console, żeby testy mogły je uruchomić w pamięci.
    internal static int Run(string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr)
    {
        string? outputSvgPath = null;
        bool dumpDrawing = false;
        bool dumpTree = false;
        var sourceArgs = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--help" or "-h":
                    PrintHelp(stdout);
                    return ExitSuccess;

                case "-o" or "--output":
                    if (i + 1 >= args.Length)
                    {
                        return InputError(stderr, "opcja -o wymaga podania ścieżki pliku SVG.");
                    }
                    outputSvgPath = args[++i];
                    break;

                case "--rysunek":
                    dumpDrawing = true;
                    break;

                case "--drzewo":
                    dumpTree = true;
                    break;

                case "-e" or "--eval":
                    if (i + 1 >= args.Length)
                    {
                        return InputError(stderr, "opcja -e wymaga podania kodu programu.");
                    }
                    sourceArgs.Add(args[i]);
                    sourceArgs.Add(args[++i]);
                    break;

                default:
                    if (args[i] != "-" && args[i].StartsWith('-'))
                    {
                        return InputError(stderr, $"nieznana opcja '{args[i]}'.");
                    }
                    sourceArgs.Add(args[i]);
                    break;
            }
        }

        TextReader? source;
        try
        {
            source = OpenSource(sourceArgs.ToArray(), stdin);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            return InputError(stderr, $"nie można otworzyć pliku '{sourceArgs[0]}'{Reason(ex)}.");
        }

        if (source is null)
        {
            return InputError(stderr, "użycie: logomocja <plik.logo> | -e \"<kod>\" | -");
        }

        var world = new World();
        var runner = new ProgramRunner();
        RunResult result;
        try
        {
            result = dumpTree ? runner.PrintTree(source, stdout) : runner.Run(source, world, stdout);
        }
        catch (IOException)
        {
            return InputError(stderr, "nie można odczytać programu albo wypisać wyniku.");
        }
        finally
        {
            if (!ReferenceEquals(source, stdin))
            {
                source.Dispose();
            }
        }

        // Najpierw wyjście programu, potem komunikat o błędzie.
        stdout.Flush();
        if (result.ErrorMessage is not null)
        {
            stderr.WriteLine(result.ErrorMessage);
        }

        // Rysunek zostaje także po błędzie w trakcie działania programu.
        if (result.Started)
        {
            if (dumpDrawing)
            {
                world.Render(new TextDumpRenderer(stdout));
            }

            if (outputSvgPath is not null)
            {
                try
                {
                    WriteSvg(world, outputSvgPath);
                }
                catch (Exception ex) when (IsFileError(ex))
                {
                    return InputError(stderr, $"nie można zapisać pliku '{outputSvgPath}'{Reason(ex)}.");
                }
            }
        }

        return result.Status switch
        {
            RunStatus.Success => ExitSuccess,
            RunStatus.ProgramError => ExitProgramError,
            _ => ExitInternalError,
        };
    }

    private static int InputError(TextWriter stderr, string description)
    {
        stderr.WriteLine($"Błąd wejścia: {description}");
        return ExitIoError;
    }

    private static bool IsFileError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    // Komunikaty wyjątków .NET są po angielsku, więc przyczynę opisujemy sami.
    private static string Reason(Exception ex) => ex switch
    {
        FileNotFoundException => " (plik nie istnieje)",
        DirectoryNotFoundException => " (katalog nie istnieje)",
        UnauthorizedAccessException => " (brak uprawnień albo to katalog)",
        _ => "",
    };

    // Zwraca null, gdy argumenty nie wskazują dokładnie jednego źródła.
    private static TextReader? OpenSource(string[] args, TextReader stdin) => args switch
    {
        ["-e" or "--eval", var code] => new StringReader(code),
        ["-"] => stdin,
        [var path] => new StreamReader(File.OpenRead(path), Encoding.UTF8),
        [] => new StringReader("""
            oto kwadrat(x){
               wynik x * x
            }

            start {
                x <- 10
                pisz($"wynik: {kwadrat(x) + x} x")
            }
            """),
        _ => null,
    };

    private static void WriteSvg(World world, string path)
    {
        var renderer = new SvgRenderer(world.Canvas.Background);
        world.Render(renderer);
        File.WriteAllText(path, renderer.BuildSvg(), Encoding.UTF8);
    }

    private static void PrintHelp(TextWriter stdout)
    {
        stdout.WriteLine("""
            Użycie:
              logomocja <plik.logo>              uruchom program z pliku
              logomocja -e "<kod>"               uruchom program podany jako tekst
              logomocja -                        uruchom program ze standardowego wejścia
              logomocja <plik.logo> -o wynik.svg zapisz rysunek do pliku SVG
              logomocja <plik.logo> --rysunek    wypisz elementy rysunku jako tekst
              logomocja <plik.logo> --drzewo     wypisz drzewo składniowe bez uruchamiania
              logomocja --help                   pomoc
            """);
    }
}