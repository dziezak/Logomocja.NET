using System.Text;
using Logomocja.Cli;

namespace Logomocja.Tests.Cli;

public sealed class CliTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("logomocja-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static (int Code, string Out, string Err) Run(string[] args, string stdin = "")
    {
        var stdout = new StringWriter { NewLine = "\n" };
        var stderr = new StringWriter { NewLine = "\n" };
        int code = Program.Run(args, new StringReader(stdin), stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }

    private string PathOf(string name) => Path.Combine(_directory, name);

    [Fact]
    public void Program_CanComeFromFileTextOrStandardInput()
    {
        File.WriteAllText(PathOf("a.logo"), "start { pisz(\"zażółć\") }", Encoding.UTF8);

        Assert.Equal((0, "zażółć\n", ""), Run([PathOf("a.logo")]));
        Assert.Equal((0, "tekst\n", ""), Run(["-e", "start { pisz(\"tekst\") }"]));
        Assert.Equal((0, "wejście\n", ""), Run(["-"], "start { pisz(\"wejście\") }"));
        Assert.Equal((0, "wynik: 110 x\n", ""), Run([]));
    }

    [Fact]
    public void ProgramError_GivesCode1AndMessageOnStandardError()
    {
        Assert.Equal(
            (1, "a\n", "Błąd wykonania (linia 1, kol. 26): Dzielenie przez zero.\n"),
            Run(["-e", "start { pisz(\"a\") x <- 1 / 0 }"]));
        Assert.Equal(
            (1, "", "Błąd składni (linia 1, kol. 14): Oczekiwano wyrażenia po '<-', a znaleziono '}'.\n"),
            Run(["-e", "start { x <- }"]));
    }

    [Fact]
    public void InputError_GivesCode2AndPolishMessage()
    {
        string missing = PathOf("brak.logo");
        string missingDirectory = Path.Combine(PathOf("brak"), "a.logo");

        Assert.Equal((2, "", $"Błąd wejścia: nie można otworzyć pliku '{missing}' (plik nie istnieje).\n"), Run([missing]));
        Assert.Equal(
            (2, "", $"Błąd wejścia: nie można otworzyć pliku '{missingDirectory}' (katalog nie istnieje).\n"),
            Run([missingDirectory]));
        Assert.Equal(
            (2, "", $"Błąd wejścia: nie można otworzyć pliku '{_directory}' (brak uprawnień albo to katalog).\n"),
            Run([_directory]));
        Assert.Equal((2, "", "Błąd wejścia: nie można otworzyć pliku ''.\n"), Run([""]));
    }

    [Theory]
    [InlineData("Błąd wejścia: opcja -o wymaga podania ścieżki pliku SVG.\n", "-o")]
    [InlineData("Błąd wejścia: opcja -e wymaga podania kodu programu.\n", "-e")]
    [InlineData("Błąd wejścia: nieznana opcja '--cos'.\n", "--cos")]
    [InlineData("Błąd wejścia: użycie: logomocja <plik.logo> | -e \"<kod>\" | -\n", "a", "b")]
    public void WrongArguments_GiveCode2(string expected, params string[] args) =>
        Assert.Equal((2, "", expected), Run(args));

    [Fact]
    public void FailureWhileReadingProgram_GivesCode2()
    {
        var stderr = new StringWriter { NewLine = "\n" };

        int code = Program.Run(["-"], new FailingReader(), TextWriter.Null, stderr);

        Assert.Equal(2, code);
        Assert.Equal("Błąd wejścia: nie można odczytać programu albo wypisać wyniku.\n", stderr.ToString());
    }

    [Fact]
    public void Help_PrintsUsage()
    {
        var (code, output, _) = Run(["--help"]);

        Assert.Equal(0, code);
        Assert.StartsWith("Użycie:", output);
    }

    [Fact]
    public void Tree_IsPrintedWithoutRunning()
    {
        var (code, output, _) = Run(["--drzewo", "-e", "start { pisz(1 + 2) }"]);

        Assert.Equal(0, code);
        Assert.Contains("(call pisz (+ 1 2))", output);
        Assert.DoesNotContain("3", output);
    }

    [Fact]
    public void TextDrawing_ContainsElementsInOrder()
    {
        var (code, output, _) = Run(
        [
            "--rysunek", "-e",
            "start { pisz(\"a\") początek_wypełnienia() powtórz (3) { np(10) pw(90) } koniec_wypełnienia() okrąg(5) }",
        ]);

        Assert.Equal(0, code);
        Assert.Equal(
            ["a", "LINE", "LINE", "LINE", "POLYGON", "CIRCLE", "TURTLE"],
            output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(' ')[0]));
    }

    [Fact]
    public void Svg_IsSavedAlsoAfterRuntimeError()
    {
        Assert.Equal(0, Run(["-e", "start { np(10) }", "-o", PathOf("ok.svg")]).Code);
        Assert.Equal(1, Run(["-e", "start { np(10) rzuć \"bum\" }", "-o", PathOf("blad.svg")]).Code);

        Assert.Contains("<line ", File.ReadAllText(PathOf("ok.svg")));
        Assert.Equal(File.ReadAllText(PathOf("ok.svg")), File.ReadAllText(PathOf("blad.svg")));
    }

    [Fact]
    public void Svg_IsNotSavedWhenProgramDidNotStart()
    {
        Assert.Equal(1, Run(["-e", "start { nieznana() }", "-o", PathOf("nic.svg")]).Code);
        Assert.False(File.Exists(PathOf("nic.svg")));
    }

    [Fact]
    public void Svg_ThatCannotBeSaved_GivesCode2()
    {
        string path = Path.Combine(PathOf("brak"), "a.svg");

        Assert.Equal(
            (2, "", $"Błąd wejścia: nie można zapisać pliku '{path}' (katalog nie istnieje).\n"),
            Run(["-e", "start { }", "-o", path]));
    }

    private sealed class FailingReader : TextReader
    {
        public override int Peek() => throw new IOException("disk");
        public override int Read() => throw new IOException("disk");
    }
}
