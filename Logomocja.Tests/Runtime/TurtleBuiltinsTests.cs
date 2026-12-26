using Logomocja.Core;
using Logomocja.Tests.Core;
using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class TurtleBuiltinsTests
{
    [Fact]
    public void Movement_LongAndShortNamesAreEquivalent()
    {
        TestRenderer full = RunOk("start { naprzód(10) prawo(90) naprzód(5) lewo(45) naprzód(1) }").Drawing;
        TestRenderer abbreviated = RunOk("start { np(10) pw(90) np(5) lw(45) np(1) }").Drawing;

        Assert.Equal(3, full.Lines.Count);
        Assert.Equal(full.Lines, abbreviated.Lines);
    }

    [Fact]
    public void GoToAndHome_DrawLines()
    {
        ProgramRun run = RunOk("start { idź_do(3, 4) ustaw_kierunek(-90) pisz(kierunek()) środek() pisz(kierunek()) }");

        Assert.Equal("270\n0", run.Output);
        Assert.Equal(
            [(new Position(0, 0), new Position(3, 4)), (new Position(3, 4), new Position(0, 0))],
            run.Drawing.Lines.Select(l => (l.A, l.B)));
    }

    [Fact]
    public void Pen_StateColorAndSizeAreUsedByLines()
    {
        ProgramRun run = RunOk("""
            start {
                podnieś_pisak() np(1) opuść_pisak()
                kolor_pisaka(1, 2, 3) grubość(2.5) np(1)
            }
            """);

        var line = Assert.Single(run.Drawing.Lines);
        Assert.Equal(new Color(1, 2, 3), line.Color);
        Assert.Equal(2.5f, line.Thickness);
    }

    [Fact]
    public void FillCircleAndVisibility()
    {
        ProgramRun run = RunOk("""
            start {
                ukryj_żółwia()
                kolor_wypełnienia(1, 1, 1)
                początek_wypełnienia()
                powtórz (3) { np(10) pw(120) }
                koniec_wypełnienia()
                okrąg(5)
            }
            """);

        Assert.Equal(["Line", "Line", "Line", "Fill", "Circle"], run.Drawing.Order);
        Assert.Equal(["Turtle"], RunOk("start { ukryj_żółwia() pokaż_żółwia() }").Drawing.Order);
    }

    [Fact]
    public void FilledCircle_IsDrawnAtTurtleInFillColor()
    {
        ProgramRun run = RunOk("""
            start {
                ukryj_żółwia()
                a <- żółw("Ala", pos(3, 4), 0, Kolor(9, 9, 9))
                a.kolor_wypełnienia(1, 2, 3)
                a.koło(2.5)
                koło(1)
            }
            """);

        Assert.Equal(
            [
                new TestRenderer.DiscCall(new Position(3, 4), 2.5f, new Color(1, 2, 3)),
                new TestRenderer.DiscCall(new Position(0, 0), 1f, Color.Black),
            ],
            run.Drawing.Discs);
        Assert.Equal(["Disc", "Disc", "Turtle"], run.Drawing.Order);
    }

    [Fact]
    public void Circles_AreNotDrawnWithPenUp()
    {
        ProgramRun run = RunOk("start { podnieś_pisak() koło(10) np(150) koło(10) okrąg(100) }");

        Assert.Equal(["Turtle"], run.Drawing.Order);
        Assert.Equal(["Disc", "Circle", "Turtle"], RunOk("start { podnieś_pisak() opuść_pisak() koło(10) okrąg(10) }").Drawing.Order);
    }

    [Fact]
    public void EndFill_WithoutBeginFill_DrawsNothing() =>
        Assert.Equal(["Turtle"], RunOk("start { koniec_wypełnienia() }").Drawing.Order);

    [Fact]
    public void ClearAndBackground_ChangeCanvas()
    {
        ProgramRun run = RunOk("start { np(10) kolor_tła(9, 8, 7) wyczyść() }");

        Assert.Empty(run.Drawing.Lines);
        Assert.Equal(new Color(9, 8, 7), run.World.Canvas.Background);
    }

    [Fact]
    public void State_CanBeReadByFunctionsMethodsAndProperties()
    {
        string output = OutputOf("""
            start {
                a <- żółw("Ala", pos(1, 2), 450, Kolor(3, 4, 5))
                a.Run() { pisz($"{poz_x()} {poz_y()} {kierunek()}") }
                pisz($"{a.nazwa()} {a.pozycja()} {a.kolor()}")
                pisz($"{a.name} {a.pos} {a.heading} {a.color}")
            }
            """);

        Assert.Equal("1 2 90\nAla (1, 2) (3, 4, 5)\nAla (1, 2) 90 (3, 4, 5)", output);
    }

    [Fact]
    public void ColorProperty_IsTheCurrentPenColor()
    {
        string output = OutputOf("""
            start {
                a <- żółw("Ala")
                pisz(a.color)
                a.kolor_pisaka(255, 0, 0)
                a.kolor_wypełnienia(0, 0, 255)
                pisz(a.color)
                pisz(a.color = Kolor(255, 0, 0))
                pisz(a.color = a.kolor())
                nikt <- GetŻółw("Nikt")
                pisz(nikt?.color ?? "nie ma")
            }
            """);

        Assert.Equal("(0, 0, 0)\n(255, 0, 0)\nprawda\nprawda\nnie ma", output);
    }

    [Fact]
    public void PropertiesCanBeAssigned()
    {
        ProgramRun run = RunOk("start { a <- żółw(\"Ala\") a.pos <- pos(3, 4) a.heading <- 90 pisz($\"{a.pos} {a.heading}\") }");

        Assert.Equal("(3, 4) 90", run.Output);
        Assert.Single(run.Drawing.Lines);
    }

    [Fact]
    public void AssignedColor_ChangesOnlyThePen()
    {
        ProgramRun run = RunOk("""
            start {
                a <- żółw("Ala") b <- żółw("Bob", pos(0, 0), 0, Kolor(1, 2, 3))
                a.np(1)
                a.color <- b.color
                a.np(1)
                b.color <- Kolor(9, 9, 9)
                pisz($"{a.color} {a.kolor()} {b.color}")
            }
            """);

        Assert.Equal("(1, 2, 3) (1, 2, 3) (9, 9, 9)", run.Output);
        Assert.Equal([Color.Black, new Color(1, 2, 3)], run.Drawing.Lines.Select(line => line.Color));
        Assert.Equal(Color.Black, run.World.GetTurtle("Ala").FillColor);
    }

    [Fact]
    public void CreatingTurtleAtPosition_DrawsNoLine()
    {
        ProgramRun run = RunOk("start { żółw(\"Ala\", pos(50, 0), 90, Kolor(255, 0, 0)) }");

        Assert.Empty(run.Drawing.Lines);
        Assert.Equal(new TestRenderer.TurtleCall(new Position(50, 0), 90f, new Color(255, 0, 0)), run.Drawing.Turtles[1]);
    }

    [Fact]
    public void GetTurtle_GivesTheSameTurtleOrNull()
    {
        ProgramRun run = RunOk("""
            start {
                żółw("Ala")
                GetŻółw("Ala").np(5)
                pisz(GetŻółw("Bob") = brak)
                pisz(GetŻółw("logi").nazwa())
            }
            """);

        Assert.Equal("prawda\nlogi", run.Output);
        Assert.Equal(5f, run.World.GetTurtle("Ala").Pos.Y);
    }

    [Fact]
    public void NullConditional_SkipsCallArgumentsAndRunBlock()
    {
        string output = OutputOf("""
            oto p() { pisz("nigdy") wynik 1 }
            start {
                a <- GetŻółw("X")
                a?.np(p())
                a?.Run() { pisz("nigdy") }
                pisz(a?.pos)
                pisz(a?.nazwa() ?? "nikt")
                b <- GetŻółw("logi")
                pisz(b?.nazwa())
            }
            """);

        Assert.Equal("brak\nnikt\nlogi", output);
    }

    [Fact]
    public void RunBlocks_CanBeNested()
    {
        ProgramRun run = RunOk("""
            start {
                a <- żółw("Ala")
                b <- żółw("Bob")
                a.Run() { np(1) b.Run() { np(2) } np(3) }
                np(10)
            }
            """);

        Assert.Equal(4f, run.World.GetTurtle("Ala").Pos.Y);
        Assert.Equal(2f, run.World.GetTurtle("Bob").Pos.Y);
        Assert.Equal(10f, run.World.GetTurtle("logi").Pos.Y);
    }

    [Fact]
    public void RemovedTurtle_DisappearsButItsDrawingStays()
    {
        ProgramRun run = RunOk("start { a <- żółw(\"Ala\") a.np(5) usuń_żółwia(\"Ala\") }");

        Assert.Single(run.Drawing.Lines);
        Assert.Single(run.Drawing.Turtles);
    }

    [Theory]
    [InlineData("np(\"5\")", "typu", 3, "'naprzód' oczekuje liczby, otrzymano tekst.")]
    [InlineData("żółw(5)", "typu", 3, "'żółw' oczekuje tekstu, otrzymano liczba.")]
    [InlineData("żółw(\"A\", 5, 0, Kolor(1, 2, 3))", "typu", 3, "'żółw' oczekuje pozycji, otrzymano liczba.")]
    [InlineData("żółw(\"A\", pos(0, 0), 0, 5)", "typu", 3, "'żółw' oczekuje koloru, otrzymano liczba.")]
    [InlineData("grubość(0)", "wykonania", 3, "Grubość pisaka musi być większa od 0, otrzymano 0.")]
    [InlineData("okrąg(-1)", "wykonania", 3, "Promień okręgu musi być większy od 0, otrzymano -1.")]
    [InlineData("koło(0)", "wykonania", 3, "Promień koła musi być większy od 0, otrzymano 0.")]
    [InlineData("kolor_pisaka(0, 256, 0)", "wykonania", 3, "Składowa koloru w 'kolor_pisaka' musi być liczbą całkowitą z zakresu 0..255, otrzymano 256.")]
    [InlineData("usuń_żółwia(\"X\")", "wykonania", 3, "Nie ma żółwia 'X'.")]
    [InlineData("a.nieznana()", "wykonania", 5, "Nieznana metoda 'nieznana'.")]
    [InlineData("a.np(1, 2)", "wykonania", 5, "Metoda 'np' oczekuje 1 argumentu, podano 2.")]
    [InlineData("n.np(1)", "wykonania", 5, "Metoda 'np' wywołana na wartości 'brak'. Czy chodziło o '?.'?")]
    [InlineData("n.Run() { }", "wykonania", 3, "Blok 'Run()' wywołany na wartości 'brak'.")]
    [InlineData("x <- n.pos", "wykonania", 10, "Właściwość 'pos' odczytana z wartości 'brak'. Czy chodziło o '?.'?")]
    [InlineData("l.np(1)", "typu", 5, "Nie można wywołać metody 'np' na obiekcie typu liczba.")]
    [InlineData("l.Run() { }", "typu", 3, "Blok 'Run()' wymaga żółwia, otrzymano liczba.")]
    [InlineData("x <- l.pos", "typu", 10, "Nie można odczytać właściwości 'pos' na typie liczba.")]
    [InlineData("x <- a.wiek", "wykonania", 10, "Żółw nie ma właściwości 'wiek'.")]
    [InlineData("a.pos <- 5", "typu", 3, "Właściwość 'pos' wymaga wartości typu pozycja.")]
    [InlineData("a.color <- 5", "typu", 3, "'color' oczekuje koloru, otrzymano liczba.")]
    [InlineData("a?.color <- \"czerwony\"", "typu", 3, "'color' oczekuje koloru, otrzymano tekst.")]
    [InlineData("a.name <- \"B\"", "wykonania", 3, "Żółw nie ma właściwości do zapisu 'name'.")]
    [InlineData("a?.name <- \"B\"", "wykonania", 3, "Żółw nie ma właściwości do zapisu 'name'.")]
    [InlineData("l.pos <- pos(1, 2)", "typu", 3, "Nie można przypisać właściwości na obiekcie typu liczba.")]
    public void WrongUse_IsReportedWithPosition(string statement, string kind, int column, string description) =>
        RunFailing(
            $"start {{\na <- żółw(\"Ala\") l <- 1 n <- brak\n  {statement}\n}}",
            $"Błąd {kind} (linia 3, kol. {column}): {description}");

    [Fact]
    public void DuplicateTurtle_IsRuntimeError()
    {
        ProgramRun run = Run("start { żółw(\"Ala\") żółw(\"Ala\") }");

        Assert.StartsWith("Błąd wykonania (linia 1, kol. 21): ", run.Result.ErrorMessage);
        Assert.Contains("Ala", run.Result.ErrorMessage);
    }
}
