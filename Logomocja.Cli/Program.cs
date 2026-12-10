using System.Text;
using Logomocja.Language.Lexing;

namespace Logomocja.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            using TextReader reader = OpenSource(args);
            var lexer = new Lexer(reader);

            Token token;
            do
            {
                token = lexer.NextToken();
                Console.WriteLine(token);
            }
            while (token.Type != TokenType.Eof);

            return 0;
        }
        catch (LexerException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Błąd wejścia: {ex.Message}");
            return 2;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Błąd wejścia: {ex.Message}");
            return 2;
        }
    }

    private static TextReader OpenSource(string[] args) => args switch
    {
        ["-e" or "--eval", var code] => new StringReader(code),
        ["-"] => Console.In,
        [var path] => OpenFile(path),
        [] => new StringReader("""
             oto kwadrat(bok) {
                 powtórz (4) {
                     np(bok)
                     pw(90)
                 }
             }

             start {
                 x <- 10
                 pisz($"wynik: {x + 2.5}")
                 kwadrat(x)
             }
             """),
        _ => throw new IOException("Użycie: logomocja <plik.logo> | -e \"<kod>\" | -")
    };

    /*
    //private static StreamReader OpenFile(string path)
    private static StreamReader OpenFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Nie znaleziono pliku '{path}'.", path);
        }

        //return new StreamReader(path, Encoding.UTF8);
        return File.OpenText(path);
    }
    */

    private static TextReader OpenFile(string path)
    {
        FileStream stream = File.OpenRead(path);
        return new StreamReader(stream, Encoding.UTF8);
    }
}
