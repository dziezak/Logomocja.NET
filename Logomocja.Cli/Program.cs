using System.Text;
using Logomocja.Core;
using Logomocja.Language;
using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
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

        TextReader? reader = null;
        bool ownsReader = false;
        string? outputSvgPath = null;
        bool dumpDrawing = false;
        bool dumpTree = false;
        var world = new World();

        try
        {
            var sourceArgs = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--help" or "-h":
                        PrintHelp();
                        return ExitSuccess;

                    case "-o" or "--output":
                        if (i + 1 >= args.Length)
                        {
                            Console.Error.WriteLine("Błąd wejścia: opcja -o wymaga podania ścieżki pliku SVG.");
                            return ExitIoError;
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
                        sourceArgs.Add(args[i]);
                        if (i + 1 < args.Length) sourceArgs.Add(args[++i]);
                        break;

                    default:
                        if (args[i] != "-" && args[i].StartsWith('-'))
                        {
                            Console.Error.WriteLine($"Błąd wejścia: nieznana opcja '{args[i]}'.");
                            return ExitIoError;
                        }
                        sourceArgs.Add(args[i]);
                        break;
                }
            }

            reader = OpenSource(sourceArgs.ToArray(), out ownsReader);

            var lexer = new Lexer(reader);
            var parser = new Parser(lexer);
            ProgramNode program = parser.ParseProgram();

            if (dumpTree)
            {
                var printer = new AstPrinter();
                Console.WriteLine(program.Accept(printer));
                return ExitSuccess;
            }

            var builtins = BuiltinRegistry.Create();
            var interpreter = new Interpreter(world, Console.Out, builtins);
            interpreter.Execute(program);

            WriteOutputs(world, outputSvgPath, dumpDrawing);
            return ExitSuccess;
        }
        catch (LexerException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return ExitProgramError;
        }
        catch (ParserException ex)
        {
            Console.Error.WriteLine($"Błąd składni (linia {ex.Position.Line}, kol. {ex.Position.Column}): {ex.Message}");
            return ExitProgramError;
        }
        catch (RuntimeError ex)
        {
            string kind = ex.Kind == RuntimeErrorKind.Type ? "typu" : "wykonania";
            Console.Error.WriteLine($"Błąd {kind} (linia {ex.Position.Line}, kol. {ex.Position.Column}): {ex.Message}");
            WriteOutputs(world, outputSvgPath, dumpDrawing);
            return ExitProgramError;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Błąd wejścia: {ex.Message}");
            return ExitIoError;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Błąd wejścia: {ex.Message}");
            return ExitIoError;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Błąd wewnętrzny: {ex.Message}");
            return ExitInternalError;
        }
        finally
        {
            if (ownsReader)
            {
                reader?.Dispose();
            }
        }
    }

    private static TextReader OpenSource(string[] args, out bool ownsReader)
    {
        switch (args)
        {
            case ["-e" or "--eval", var code]:
                ownsReader = true;
                return new StringReader(code);
            case ["-"]:
                ownsReader = false;
                return Console.In;
            case [var path]:
                ownsReader = true;
                return OpenFile(path);
            case []:
                ownsReader = true;
                return new StringReader("""
                oto kwadrat(x){
                   wynik x * x
                }

                start {
                    x <- 10
                    pisz($"wynik: {kwadrat(x) + x} x")
                }
                """);
            default:
                ownsReader = false;
                throw new IOException("Użycie: logomocja <plik.logo> | -e \"<kod>\" | -");
        }
    }

    private static TextReader OpenFile(string path)
    {
        FileStream stream = File.OpenRead(path);
        return new StreamReader(stream, Encoding.UTF8);
    }

    private static void WriteOutputs(World world, string? outputSvgPath, bool dumpDrawing)
    {
        if (dumpDrawing)
        {
            var textRenderer = new TextDumpRenderer(Console.Out);
            world.Render(textRenderer);
        }

        if (outputSvgPath is not null)
        {
            var svgRenderer = new SvgRenderer(world.Canvas.Background);
            world.Render(svgRenderer);
            File.WriteAllText(outputSvgPath, svgRenderer.BuildSvg(), Encoding.UTF8);
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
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