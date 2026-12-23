using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class InterpreterProcedureTests
{
    [Fact]
    public void Return_FromDoublyNestedLoop_LeavesWholeProcedure()
    {
        string output = OutputOf("""
            oto f() {
                i <- 0
                powtórz (10) {
                    powtórz (10) {
                        i <- i + 1
                        jeżeli (i = 13) { wynik i }
                    }
                }
                wynik -1
            }
            start { pisz(f()) pisz(f() + 1) }
            """);

        Assert.Equal("13\n14", output);
    }

    [Fact]
    public void ResultOfCall_IsComputedOnceAndReusable()
    {
        string output = OutputOf("""
            oto f() { pisz("f") wynik 2 }
            start { x <- f() pisz(x + x * x) }
            """);

        Assert.Equal("f\n6", output);
    }

    [Fact]
    public void ResultOfCall_CanBeIgnored() =>
        Assert.Equal("koniec", OutputOf("oto f() { wynik 2 } start { f() pisz(\"koniec\") }"));

    [Fact]
    public void ProcedureWithoutReturn_GivesNull() =>
        Assert.Equal("prawda", OutputOf("oto f() { } start { pisz(f() = brak) }"));

    [Fact]
    public void Arguments_ArePassedByValue()
    {
        string output = OutputOf("""
            oto zmień(x) { x <- x + 1 wynik x }
            start { x <- 1 pisz(zmień(x)) pisz(x) }
            """);

        Assert.Equal("2\n1", output);
    }

    [Fact]
    public void Turtle_IsPassedByReference()
    {
        ProgramRun run = RunOk("""
            oto przesuń(ż) { ż.np(10) }
            start { a <- żółw("Ala") b <- a przesuń(a) przesuń(b) }
            """);

        Assert.Equal(20f, run.World.GetTurtle("Ala").Pos.Y);
    }

    [Fact]
    public void Arguments_AreEvaluatedFromLeftToRight()
    {
        string output = OutputOf("""
            oto p(x) { pisz(x) wynik x }
            oto f(a, b) { wynik a - b }
            start { pisz(f(p(5), p(3))) }
            """);

        Assert.Equal("5\n3\n2", output);
    }

    [Fact]
    public void Recursion_KeepsSeparateVariablesForEachCall()
    {
        string output = OutputOf("""
            oto silnia(n) {
                jeżeli (n < 2) { wynik 1 }
                m <- silnia(n - 1)
                wynik n * m
            }
            start { pisz(silnia(10)) }
            """);

        Assert.Equal("3628800", output);
    }

    [Fact]
    public void MutualRecursion_Works()
    {
        string output = OutputOf("""
            oto parzysta(n) { jeżeli (n = 0) { wynik prawda } wynik nieparzysta(n - 1) }
            oto nieparzysta(n) { jeżeli (n = 0) { wynik fałsz } wynik parzysta(n - 1) }
            start { pisz(parzysta(10)) }
            """);

        Assert.Equal("prawda", output);
    }

    [Fact]
    public void Procedure_DoesNotSeeCallersVariables() =>
        RunFailing(
            "oto f() { wynik g } start { g <- 1 x <- f() }",
            "Błąd wykonania (linia 1, kol. 17): Nieznana zmienna 'g'.");

    [Fact]
    public void Procedure_DoesNotLeakItsVariables() =>
        RunFailing(
            "oto f() { g <- 1 } start { f() pisz(g) }",
            "Błąd wykonania (linia 1, kol. 37): Nieznana zmienna 'g'.");

    [Fact]
    public void Blocks_DoNotCreateScope() =>
        Assert.Equal("2", OutputOf("start { jeżeli (prawda) { x <- 1 } powtórz (1) { x <- x + 1 } pisz(x) }"));

    [Fact]
    public void ProcedureCalledOnTurtle_UsesThatTurtle()
    {
        ProgramRun run = RunOk("oto krok(d) { np(d) } start { a <- żółw(\"Ala\") a.krok(5) krok(7) }");

        Assert.Equal(5f, run.World.GetTurtle("Ala").Pos.Y);
        Assert.Equal(7f, run.World.GetTurtle("logi").Pos.Y);
    }
}
