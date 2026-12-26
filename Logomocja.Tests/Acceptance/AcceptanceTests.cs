using System.Globalization;
using System.Text.RegularExpressions;
using Logomocja.Cli;

namespace Logomocja.Tests.Acceptance;

// Każdy plik cases/nazwa.logo to osobny test. Obok niego leżą:
//   nazwa.out      oczekiwane standardowe wyjście
//   nazwa.err      oczekiwane wyjście błędów (brak pliku oznacza puste)
//   nazwa.kod      oczekiwany kod wyjścia
//   nazwa.rysunek  opcjonalnie: oczekiwany wynik opcji --rysunek
//   nazwa.drzewo   opcjonalnie: oczekiwany wynik opcji --drzewo
public sealed partial class AcceptanceTests
{
    private const double Tolerance = 1e-3;

    private static readonly string CasesDirectory = Path.Combine(AppContext.BaseDirectory, "Acceptance", "cases");

    public static TheoryData<string> Cases() =>
        new(Directory.GetFiles(CasesDirectory, "*.logo").Select(path => Path.GetFileNameWithoutExtension(path)).Order());

    [Theory]
    [MemberData(nameof(Cases))]
    public void Program_GivesExpectedResult(string name)
    {
        var (code, output, error) = Run(PathOf(name, ".logo"));

        Assert.Equal(Expected(name, ".out"), output);
        Assert.Equal(File.Exists(PathOf(name, ".err")) ? Expected(name, ".err") : "", error);
        Assert.Equal(int.Parse(Expected(name, ".kod"), CultureInfo.InvariantCulture), code);

        if (File.Exists(PathOf(name, ".rysunek")))
        {
            string withDrawing = Run(PathOf(name, ".logo"), "--rysunek").Output;
            Assert.StartsWith(output, withDrawing);
            AssertSameDrawing(Expected(name, ".rysunek"), withDrawing[output.Length..]);
        }

        if (File.Exists(PathOf(name, ".drzewo")))
        {
            Assert.Equal((0, Expected(name, ".drzewo"), ""), Run(PathOf(name, ".logo"), "--drzewo"));
        }
    }

    private static string PathOf(string name, string extension) => Path.Combine(CasesDirectory, name + extension);

    private static string Expected(string name, string extension) =>
        File.ReadAllText(PathOf(name, extension)).ReplaceLineEndings("\n");

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        var stdout = new StringWriter { NewLine = "\n" };
        var stderr = new StringWriter { NewLine = "\n" };
        int code = Program.Run(args, TextReader.Null, stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }

    private static void AssertSameDrawing(string expected, string actual)
    {
        Assert.Equal(NumberPattern().Replace(expected, "#"), NumberPattern().Replace(actual, "#"));
        foreach ((double e, double a) in Numbers(expected).Zip(Numbers(actual)))
        {
            Assert.Equal(e, a, Tolerance);
        }
    }

    private static IEnumerable<double> Numbers(string text) =>
        NumberPattern().Matches(text).Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture));

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex NumberPattern();
}
