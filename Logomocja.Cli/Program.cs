using System.Text;
using Logomocja.Language.Lexing;

namespace Logomocja.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        TextReader? reader = null;
        bool ownsReader = false;

        try
        {
            reader = OpenSource(args, out ownsReader);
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
        finally
        {
            if (ownsReader){
                reader?.Dispose();
            }
        }
    }

    private static TextReader OpenSource(string[] args, out bool ownsReader)
    {
        switch(args){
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
}

/*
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

*/