using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class NullConditionalTests
{
    private const string Prefix = """
        oto nigdy() { pisz("NIGDY") wynik 1 }
        oto nic() { }
        start { a <- GetŻółw("X") ż <- GetŻółw("logi")

        """;

    [Theory]
    [InlineData("a?.nazwa().kolor()")]
    [InlineData("a?.nie_ma().tego_też(nigdy()).ani_tego()")]
    [InlineData("a?.pos.x")]
    [InlineData("a?.pos.x()")]
    [InlineData("a?.nazwa().pos")]
    [InlineData("a?.nazwa()?.kolor()")]
    [InlineData("(a?.nazwa()).kolor()")]
    [InlineData("GetŻółw(\"Y\")?.nazwa().kolor()")]
    [InlineData("ż?.nic()?.np(nigdy()).pw(nigdy())")]
    public void SkippedChain_GivesNull(string expression) =>
        Assert.Equal("brak prawda zapas", OutputOf($$"""
            {{Prefix}}pisz($"{ {{expression}} } { {{expression}} = brak } { {{expression}} ?? "zapas" }") }
            """));

    [Theory]
    [InlineData("a?.np(nigdy()).pw(nigdy())")]
    [InlineData("a?.np(1).Run() { nigdy() }")]
    [InlineData("a?.np(1)?.Run() { nigdy() }")]
    [InlineData("a?.pos.np(nigdy())")]
    [InlineData("a?.pos <- pos(nigdy(), 1)")]
    [InlineData("a?.heading <- nigdy()")]
    [InlineData("a?.color <- Kolor(nigdy(), 0, 0)")]
    [InlineData("a?.nie_ma <- nigdy()")]
    [InlineData("a?.nic().pos <- pos(nigdy(), 1)")]
    [InlineData("a?.nic()?.pos <- pos(nigdy(), 1)")]
    [InlineData("ż?.nic()?.pos <- pos(nigdy(), 1)")]
    public void SkippedChainStatement_DoesNothing(string statement)
    {
        ProgramRun run = RunOk($"{Prefix}{statement} pisz(\"dalej\") }}");

        Assert.Equal("dalej", run.Output);
        Assert.Empty(run.Drawing.Lines);
    }

    [Theory]
    [InlineData("ż?.nic().np(1)", 10, "Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?")]
    [InlineData("a.np(1).pw(2)", 3, "Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?")]
    [InlineData("x <- ż?.nic().pos", 15, "Właściwość 'pos' odczytana z wartości 'brak'. Czy chodziło o '?.'?")]
    [InlineData("ż?.nic().Run() { }", 1, "Blok 'Run()' wywołany na wartości 'brak'.")]
    [InlineData("b <- a?.nazwa() b.np(1)", 19, "Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?")]
    public void NullReturnedInsideChain_IsStillAnError(string statement, int column, string description) =>
        RunFailing(
            $"{Prefix}{statement} }}",
            $"Błąd wykonania (linia 4, kol. {column}): {description}");

    [Theory]
    [InlineData("a.pos <- pos(1, 1)")]
    [InlineData("a.color <- Kolor(1, 2, 3)")]
    [InlineData("ż?.nic().pos <- pos(1, 1)")]
    public void AssignmentToNullWithPlainDot_IsStillAnError(string statement) =>
        RunFailing(
            $"{Prefix}{statement} }}",
            "Błąd typu (linia 4, kol. 1): Nie można przypisać właściwości na obiekcie typu brak.");

    [Fact]
    public void AssignmentToExistingTarget_ChangesTheTurtle()
    {
        ProgramRun run = RunOk($$"""
            {{Prefix}}ż?.pos <- pos(3, 4) ż?.heading <- 90 ż?.color <- Kolor(1, 2, 3)
            pisz($"{ż.pos} {ż.heading} {ż.color}") }
            """);

        Assert.Equal("(3, 4) 90 (1, 2, 3)", run.Output);
        Assert.Single(run.Drawing.Lines);
    }

    [Fact]
    public void ExistingTarget_IsUsedNormally()
    {
        ProgramRun run = RunOk($"{Prefix}ż?.np(10) pisz(ż?.pozycja()) pisz(ż?.name) }}");

        Assert.Equal("(0, 10)\nlogi", run.Output);
        Assert.Single(run.Drawing.Lines);
    }

    [Fact]
    public void Target_IsEvaluatedOnceAndBeforeArguments() =>
        Assert.Equal("cel\nargument\n(0, 5)", OutputOf("""
            oto cel() { pisz("cel") wynik GetŻółw("logi") }
            oto argument() { pisz("argument") wynik 5 }
            start { cel().np(argument()) pisz(pozycja()) }
            """));
}
