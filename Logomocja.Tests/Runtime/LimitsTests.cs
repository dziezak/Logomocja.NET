using System.Text;
using Logomocja.Core;
using Logomocja.Runtime;
using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class LimitsTests
{
    private static ProgramRunner With(InterpreterOptions options) => new(options);

    [Theory]
    [InlineData("np(1)")]
    [InlineData("idź_do(1, 1)")]
    [InlineData("środek()")]
    [InlineData("okrąg(5)")]
    [InlineData("koło(5)")]
    public void Drawing_UpToLimitWorks_NextElementIsRuntimeError(string command)
    {
        ProgramRunner runner = With(new InterpreterOptions(MaxDrawables: 3));

        Assert.Equal(3, RunOk($"start {{ powtórz (3) {{ {command} }} }}", runner).World.Canvas.Count);
        ProgramRun run = RunFailing(
            $"start {{ powtórz (3) {{ {command} }}\n{command} }}",
            "Błąd wykonania (linia 2, kol. 1): Rysunek ma zbyt wiele elementów (najwyżej 3).",
            runner);
        Assert.Equal(3, run.World.Canvas.Count);
    }

    [Fact]
    public void DrawingLimit_AppliesToAssignedPositionAndFigures()
    {
        ProgramRunner runner = With(new InterpreterOptions(MaxDrawables: 1));
        const string Message = "Rysunek ma zbyt wiele elementów (najwyżej 1).";

        RunFailing("start { np(1) l <- GetŻółw(\"logi\")\nl.pos <- pos(5, 5) }", $"Błąd wykonania (linia 2, kol. 1): {Message}", runner);
        RunFailing(
            "start { początek_wypełnienia() podnieś_pisak() np(1) pw(90) np(1) opuść_pisak() np(1)\nkoniec_wypełnienia() }",
            $"Błąd wykonania (linia 2, kol. 1): {Message}",
            runner);
    }

    [Fact]
    public void DrawingLimit_DoesNotCountMovesWithPenUpAndClearedElements() =>
        Assert.Equal(2, RunOk(
            "start { np(1) np(1) podnieś_pisak() np(1) opuść_pisak() wyczyść() np(1) np(1) }",
            With(new InterpreterOptions(MaxDrawables: 2))).World.Canvas.Count);

    [Fact]
    public void DrawingLimit_CanBeCaught()
    {
        ProgramRun run = RunOk(
            "start { spróbuj { powtórz (1000000000) { np(1) } } złap (e) { pisz(e) } pisz(\"dalej\") }",
            With(new InterpreterOptions(MaxDrawables: 5)));

        Assert.Equal("Błąd wykonania (linia 1, kol. 42): Rysunek ma zbyt wiele elementów (najwyżej 5).\ndalej", run.Output);
    }

    [Fact]
    public void FilledFigure_UpToLimitWorks_NextPointIsRuntimeError()
    {
        ProgramRunner runner = With(new InterpreterOptions(MaxFillPoints: 4));

        ProgramRun full = RunOk("start { początek_wypełnienia() powtórz (3) { np(1) pw(90) } koniec_wypełnienia() np(1) }", runner);
        Assert.Equal(4, Assert.Single(full.Drawing.Polygons).Count);

        ProgramRun run = RunFailing(
            "start { początek_wypełnienia() powtórz (3) { np(1) }\nnp(1) }",
            "Błąd wykonania (linia 2, kol. 1): Wypełniana figura ma zbyt wiele punktów (najwyżej 4).",
            runner);
        Assert.Equal(new Position(0, 3), run.World.GetTurtle("logi").Pos);
    }

    [Fact]
    public void Turtles_UpToLimitWork_NextOneIsRuntimeError()
    {
        ProgramRunner runner = With(new InterpreterOptions(MaxTurtles: 2));

        RunOk("start { żółw(\"A\") usuń_żółwia(\"A\") żółw(\"B\") }", runner);
        RunFailing(
            "start { żółw(\"A\")\nżółw(\"B\") }",
            "Błąd wykonania (linia 2, kol. 1): Zbyt wiele żółwi (najwyżej 2).",
            runner);
    }

    [Fact]
    public void Text_LongerThanLimit_IsRuntimeError() =>
        RunFailing(
            "start { x <- \"abc\" + \"def\"\ny <- x + \"g\" }",
            "Błąd wykonania (linia 2, kol. 8): Przekroczono maksymalną długość tekstu (6 znaków).",
            With(new InterpreterOptions(MaxTextLength: 6)));

    [Fact]
    public void Output_LongerThanLimit_IsRuntimeError()
    {
        ProgramRun run = RunFailing(
            "start { powtórz (3) { pisz(\"ab\") } }",
            "Błąd wykonania (linia 1, kol. 23): Program wypisał zbyt dużo tekstu (najwyżej 6 znaków).",
            With(new InterpreterOptions(MaxOutputLength: 6)));

        Assert.Equal("ab\nab", run.Output);
    }

    [Fact]
    public void OutOfMemory_IsProgramErrorAtLastStatement_AndFreesDrawing()
    {
        var world = new World();

        RunResult result = new ProgramRunner().Run(
            new StringReader("start { np(1) żółw(\"A\")\nspróbuj { pisz(1) } złap (e) { } }"),
            world,
            new FullMemoryWriter());

        Assert.Equal(
            new RunResult(RunStatus.ProgramError, "Błąd wykonania (linia 2, kol. 11): Programowi zabrakło pamięci.", Started: true),
            result);
        Assert.Equal(0, world.Canvas.Count);
        Assert.Equal("logi", Assert.Single(world.Turtles).Name);
    }

    [Fact]
    public void OutOfMemory_WhileReadingProgram_IsProgramError()
    {
        RunResult result = new ProgramRunner().Run(new FullMemoryReader(), new World(), TextWriter.Null);

        Assert.Equal(new RunResult(RunStatus.ProgramError, "Błąd wykonania: Programowi zabrakło pamięci.", Started: false), result);
    }

    private sealed class FullMemoryWriter : TextWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
        public override void Write(char value) => throw new OutOfMemoryException();
    }

    private sealed class FullMemoryReader : TextReader
    {
        public override int Read() => throw new OutOfMemoryException();
    }
}
