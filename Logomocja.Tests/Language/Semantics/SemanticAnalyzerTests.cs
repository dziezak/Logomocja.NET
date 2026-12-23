using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Logomocja.Language.Semantics;
using static Logomocja.Tests.Parsing.ParserTestHelper;

namespace Logomocja.Tests.Semantics;

public sealed class SemanticAnalyzerTests
{
    private static readonly Dictionary<string, IReadOnlyList<int>> Builtins = new()
    {
        ["pisz"] = [1],
        ["żółw"] = [1, 4],
        ["środek"] = [0],
    };

    private static void Check(string source) => SemanticAnalyzer.Check(ParseProgramText(source), Builtins);

    private static void Fails(string source, int column, string description)
    {
        var ex = Assert.Throws<ParserException>(() => Check(source));

        Assert.Equal(new SourcePosition(1, column), ex.Position);
        Assert.Equal($"Błąd składni (linia 1, kol. {column}): {description}", ex.Message);
    }

    [Theory]
    [InlineData("oto f(a, b) { wynik a + b } start { pisz(f(1, 2)) }")]
    [InlineData("start { żółw(1) żółw(1, 2, 3, 4) środek() }")]
    [InlineData("oto a() { b() } oto b() { a() } start { a() }")]
    [InlineData("oto f(a) { } oto g(a) { } start { f(1) g(1) }")]
    [InlineData("oto f() { powtórz (1) { jeżeli (prawda) { wynik 1 } } } start { }")]
    [InlineData("start { x.nieznana(1, 2, 3) x?.nieznana() x.pole <- 1 }")]
    public void CorrectProgram_Passes(string source) => Check(source);

    [Theory]
    [InlineData("start { nieznana() }", 9)]
    [InlineData("oto f() { nieznana() } start { }", 11)]
    [InlineData("start { jeżeli (fałsz) { nieznana() } }", 26)]
    [InlineData("start { jeżeli (prawda) { } inaczej { nieznana() } }", 39)]
    [InlineData("start { jeżeli (nieznana()) { } }", 17)]
    [InlineData("start { powtórz (nieznana()) { } }", 18)]
    [InlineData("start { powtórz (0) { nieznana() } }", 23)]
    [InlineData("start { spróbuj { nieznana() } złap (e) { } }", 19)]
    [InlineData("start { spróbuj { } złap (e) { nieznana() } }", 32)]
    [InlineData("start { rzuć nieznana() }", 14)]
    [InlineData("oto f() { wynik nieznana() } start { }", 17)]
    [InlineData("start { x <- 1 + -nieznana() }", 19)]
    [InlineData("start { x <- $\"a {nieznana()}\" }", 19)]
    [InlineData("start { x <- nieznana().pos }", 14)]
    [InlineData("start { nieznana().np(1) }", 9)]
    [InlineData("start { x?.np(nieznana()) }", 15)]
    [InlineData("start { x.pos <- nieznana() }", 18)]
    [InlineData("start { nieznana().pos <- 1 }", 9)]
    [InlineData("start { nieznana().Run() { } }", 9)]
    [InlineData("start { x.Run() { nieznana() } }", 19)]
    public void UnknownProcedure_IsFoundEverywhere(string source, int column) =>
        Fails(source, column, "Nieznana procedura 'nieznana'.");

    [Theory]
    [InlineData("start { pisz() }", 9, "Procedura 'pisz' oczekuje 1 argumentu, podano 0.")]
    [InlineData("start { środek(1) }", 9, "Procedura 'środek' oczekuje 0 argumentów, podano 1.")]
    [InlineData("start { żółw(1, 2) }", 9, "Procedura 'żółw' oczekuje 1 lub 4 argumentów, podano 2.")]
    [InlineData("oto f(a, b) { } start { f(1) }", 25, "Procedura 'f' oczekuje 2 argumentów, podano 1.")]
    public void WrongArgumentCount_IsReported(string source, int column, string description) =>
        Fails(source, column, description);

    [Theory]
    [InlineData("start { wynik 1 }", 9)]
    [InlineData("oto f() { wynik 1 } start { powtórz (1) { wynik 1 } }", 43)]
    public void ReturnOutsideProcedure_IsReported(string source, int column) =>
        Fails(source, column, "'wynik' jest dozwolone tylko wewnątrz procedury.");

    [Theory]
    [InlineData("oto f() { } oto f(a) { } start { }", 13, "Procedura 'f' jest już zdefiniowana.")]
    [InlineData("oto pisz(a) { } start { }", 1, "Nazwa 'pisz' jest zajęta przez funkcję wbudowaną.")]
    [InlineData("oto f(a, b, a) { } start { }", 1, "Parametr 'a' procedury 'f' jest powtórzony.")]
    public void DuplicateName_IsReported(string source, int column, string description) =>
        Fails(source, column, description);
}
