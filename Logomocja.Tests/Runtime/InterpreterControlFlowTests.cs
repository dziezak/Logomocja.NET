using Logomocja.Runtime;
using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class InterpreterControlFlowTests
{
    [Theory]
    [InlineData(-1, "ujemna")]
    [InlineData(0, "zero")]
    [InlineData(5, "dodatnia")]
    public void If_RunsExactlyOneBranch(int x, string expected)
    {
        string output = OutputOf($$"""
            start {
                x <- {{x}}
                jeżeli (x < 0) { pisz("ujemna") }
                inaczej jeżeli (x = 0) { pisz("zero") }
                inaczej { pisz("dodatnia") }
            }
            """);

        Assert.Equal(expected, output);
    }

    [Fact]
    public void Repeat_EvaluatesCountOnce()
    {
        string output = OutputOf("""
            oto ile() { pisz("ile") wynik 3 }
            start { n <- 0 powtórz (ile()) { n <- n + 1 } pisz(n) }
            """);

        Assert.Equal("ile\n3", output);
    }

    [Fact]
    public void Repeat_ZeroTimes_SkipsBody() =>
        Assert.Equal("koniec", OutputOf("start { powtórz (0) { pisz(\"nigdy\") } pisz(\"koniec\") }"));

    [Fact]
    public void Break_LeavesOnlyInnerLoop()
    {
        string output = OutputOf("""
            start {
                i <- 0
                powtórz (3) {
                    i <- i + 1
                    powtórz (5) { przerwij }
                    pisz(i)
                }
            }
            """);

        Assert.Equal("1\n2\n3", output);
    }

    [Fact]
    public void Continue_SkipsRestOfIteration()
    {
        string output = OutputOf("""
            start {
                i <- 0
                powtórz (4) {
                    i <- i + 1
                    jeżeli (i % 2 = 0) { kontynuuj }
                    pisz(i)
                }
            }
            """);

        Assert.Equal("1\n3", output);
    }

    [Theory]
    [InlineData("jeżeli (1) { }", "Błąd typu (linia 1, kol. 17): Warunek w 'jeżeli' musi być typu logiczna, otrzymano liczba.")]
    [InlineData("powtórz (\"3\") { }", "Błąd typu (linia 1, kol. 18): 'powtórz' oczekuje liczby, otrzymano tekst.")]
    [InlineData("powtórz (1.5) { }", "Błąd wykonania (linia 1, kol. 18): Liczba powtórzeń musi być nieujemną liczbą całkowitą, otrzymano 1.5.")]
    [InlineData("powtórz (-1) { }", "Błąd wykonania (linia 1, kol. 18): Liczba powtórzeń musi być nieujemną liczbą całkowitą, otrzymano -1.")]
    public void WrongConditionOrCount_IsReported(string statement, string expectedMessage) =>
        RunFailing($"start {{ {statement} }}", expectedMessage);

    [Fact]
    public void Try_WithoutError_SkipsHandler() =>
        Assert.Equal("ok", OutputOf("start { spróbuj { pisz(\"ok\") } złap (e) { pisz(\"nie\") } }"));

    [Fact]
    public void Catch_GetsFullMessageOfRuntimeError()
    {
        string output = OutputOf("""
            start {
                spróbuj { x <- 1 / 0 pisz("nigdy") } złap (e) { pisz($"mam: {e}") }
                pisz("dalej")
            }
            """);

        Assert.Equal("mam: Błąd wykonania (linia 2, kol. 22): Dzielenie przez zero.\ndalej", output);
    }

    [Fact]
    public void Catch_GetsThrownValueUnchanged() =>
        Assert.Equal("6", OutputOf("start { spróbuj { rzuć 5 } złap (e) { pisz(e + 1) } }"));

    [Fact]
    public void Catch_CatchesErrorFromCalledProcedure() =>
        Assert.Equal("bum", OutputOf("oto f() { rzuć \"bum\" } start { spróbuj { f() } złap (e) { pisz(e) } }"));

    [Fact]
    public void ErrorInHandler_GoesToOuterTry()
    {
        string output = OutputOf("""
            start {
                spróbuj {
                    spróbuj { rzuć "a" } złap (e) { rzuć e + "b" }
                } złap (f) { pisz(f) }
            }
            """);

        Assert.Equal("ab", output);
    }

    [Fact]
    public void Try_DoesNotCatchReturnBreakAndContinue()
    {
        string output = OutputOf("""
            oto f() { spróbuj { wynik 1 } złap (e) { wynik 2 } }
            start {
                pisz(f())
                i <- 0
                powtórz (3) { i <- i + 1 spróbuj { kontynuuj } złap (e) { pisz("nie") } }
                powtórz (3) { i <- i + 1 spróbuj { przerwij } złap (e) { pisz("nie") } }
                pisz(i)
            }
            """);

        Assert.Equal("1\n4", output);
    }

    [Fact]
    public void ActiveTurtleAndScope_AreRestoredAfterCaughtError()
    {
        ProgramRun run = RunOk("""
            oto f(x) { ukryta <- 1 rzuć "bum" }
            start {
                x <- 7
                a <- żółw("Ala")
                spróbuj { a.Run() { f(1) } } złap (e) { }
                pisz(x)
                np(10)
            }
            """);

        Assert.Equal("7", run.Output);
        Assert.Equal(10f, run.World.GetTurtle("logi").Pos.Y);
        Assert.Equal(0f, run.World.GetTurtle("Ala").Pos.Y);
    }

    [Fact]
    public void ErrorInTheMiddle_KeepsOutputAndDrawing()
    {
        ProgramRun run = RunFailing(
            "start { np(10) pisz(\"przed\") x <- 1 / 0 np(10) pisz(\"po\") }",
            "Błąd wykonania (linia 1, kol. 37): Dzielenie przez zero.");

        Assert.True(run.Result.Started);
        Assert.Equal("przed", run.Output);
        Assert.Single(run.Drawing.Lines);
    }

    [Theory]
    [InlineData("start { pisz(\"a\") x <- @ }")]
    [InlineData("start { pisz(\"a\") x <- }")]
    [InlineData("start { pisz(\"a\") nieznana() }")]
    public void ErrorBeforeStart_RunsNothing(string source)
    {
        ProgramRun run = Run(source);

        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        Assert.False(run.Result.Started);
        Assert.Equal("", run.Output);
    }
}
