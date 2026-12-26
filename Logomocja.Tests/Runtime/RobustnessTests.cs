using Logomocja.Core;
using Logomocja.Runtime;
using static Logomocja.Tests.Runtime.RuntimeTestHelper;

namespace Logomocja.Tests.Runtime;

public sealed class RobustnessTests
{
    private const string Countdown = "oto f(n) { jeżeli (n = 0) { wynik 0 } wynik 1 + f(n - 1) } ";

    [Fact]
    public void Recursion_AtDepthLimit_Works()
    {
        var runner = new ProgramRunner(new InterpreterOptions(MaxCallDepth: 10));

        Assert.Equal("9", RunOk(Countdown + "start { pisz(f(9)) }", runner).Output);
        RunFailing(
            Countdown + "start { pisz(f(10)) }",
            "Błąd wykonania (linia 1, kol. 49): Przekroczono maksymalną głębokość wywołań (10).",
            runner);
    }

    [Fact]
    public void InfiniteRecursion_WithNestedExpressions_EndsWithError() =>
        RunFailing(
            "oto f(n) { wynik 1 + (1 + (1 + (1 + (1 + f(n))))) } start { f(1) }",
            "Błąd wykonania (linia 1, kol. 42): Przekroczono maksymalną głębokość wywołań (1000).");

    [Fact]
    public void InfiniteRecursion_CanBeCaught() =>
        Assert.Equal(
            "Błąd wykonania (linia 1, kol. 11): Przekroczono maksymalną głębokość wywołań (1000).",
            OutputOf("oto f() { f() } start { spróbuj { f() } złap (e) { pisz(e) } }"));

    [Theory]
    [InlineData("start { x <- ", "(", "1", ")", " }")]
    [InlineData("start { ", "powtórz (1) { ", "", "}", " }")]
    [InlineData("start { ", "jeżeli (fałsz) { } inaczej ", "{ }", "", " }")]
    [InlineData("start { x <- ", "$\"{", "1", "}\"", " }")]
    [InlineData("start { x <- ", "pos(1, ", "1", ")", " }")]
    public void VeryDeepNesting_IsSyntaxError(string start, string open, string middle, string close, string end)
    {
        string source = start + Repeat(open, 5000) + middle + Repeat(close, 5000) + end;

        ProgramRun run = Run(source);

        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        Assert.StartsWith("Błąd składni (linia 1, kol. ", run.Result.ErrorMessage);
        Assert.EndsWith("Przekroczono maksymalne zagnieżdżenie (100).", run.Result.ErrorMessage);
    }

    [Fact]
    public void LongOperatorChain_IsComputed() =>
        Assert.Equal("10000", Eval("1" + Repeat("+1", 9_999)));

    [Fact]
    public void ChainTooLongForStack_IsProgramError()
    {
        var smallStack = new ProgramRunner(stackSize: 512 * 1024);
        string chain = "1" + Repeat("+1", 100_000);

        ProgramRun run = Run($"start {{ x <- {chain} }}", smallStack);
        var tree = smallStack.PrintTree(new StringReader($"start {{ x <- {chain} }}"), TextWriter.Null);

        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        Assert.Contains("Program jest zbyt złożony", run.Result.ErrorMessage);
        Assert.Equal(RunStatus.ProgramError, tree.Status);
        Assert.Contains("Program jest zbyt złożony", tree.ErrorMessage);
    }

    [Fact]
    public void ProcedureWithLongChain_RunningOutOfStack_CanBeCaught()
    {
        var smallStack = new ProgramRunner(stackSize: 512 * 1024);
        string source = $"oto f() {{ wynik f(){Repeat("+1", 200)} }} start {{ spróbuj {{ f() }} złap (e) {{ pisz(e) }} }}";

        Assert.Contains("Program jest zbyt złożony", RunOk(source, smallStack).Output);
    }

    [Theory]
    [InlineData("x <- 79228162514264337593543950335 + 1", 38)]
    [InlineData("x <- 79228162514264337593543950335 * 10", 38)]
    [InlineData("x <- 79228162514264337593543950335 / 0.1", 38)]
    public void NumberOverflow_IsRuntimeError(string statement, int column) =>
        RunFailing(
            $"start {{\n  {statement} }}",
            $"Błąd wykonania (linia 2, kol. {column}): Przepełnienie arytmetyczne (wynik poza zakresem liczby).");

    [Fact]
    public void Factorial30_OverflowCanBeCaught()
    {
        string output = OutputOf("""
            oto silnia(n) { jeżeli (n < 2) { wynik 1 } wynik n * silnia(n - 1) }
            start { spróbuj { pisz(silnia(30)) } złap (e) { pisz(e) } }
            """);

        Assert.Equal("Błąd wykonania (linia 1, kol. 52): Przepełnienie arytmetyczne (wynik poza zakresem liczby).", output);
    }

    [Theory]
    [InlineData("poz_y()")]
    [InlineData("poz_x()", "pw(90)")]
    public void TurtlePositionOutsideNumberRange_IsRuntimeError(string read, string turn = "")
    {
        const string Far = "np(70000000000000000000000000000) ";

        ProgramRun run = Run($"start {{ {turn} {Far}{Far} pisz($\"{{pozycja()}}\") x <- {read} }}");

        Assert.Contains("E+29", run.Output);
        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        Assert.Contains("Przepełnienie arytmetyczne", run.Result.ErrorMessage);
    }

    [Fact]
    public void RepeatCount_AboveInt32_Works() =>
        Assert.Equal("1", OutputOf("start { i <- 0 powtórz (3000000000) { i <- i + 1 przerwij } pisz(i) }"));

    [Fact]
    public void RepeatCount_AboveInt64_IsRuntimeError() =>
        RunFailing(
            "start { powtórz (10000000000000000000) { } }",
            "Błąd wykonania (linia 1, kol. 18): Liczba powtórzeń jest zbyt duża: 10000000000000000000.");

    [Theory]
    [InlineData("s + s")]
    [InlineData("$\"{s}{s}\"")]
    public void GrowingText_IsStoppedAtLimit(string doubled)
    {
        ProgramRun run = Run($"start {{ s <- \"0123456789\" powtórz (40) {{ s <- {doubled} }} }}");

        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        Assert.EndsWith("Przekroczono maksymalną długość tekstu (10000000 znaków).", run.Result.ErrorMessage);
    }

    [Theory]
    [InlineData("rzuć \"bum\"", "bum")]
    [InlineData("rzuć 5", "5")]
    [InlineData("rzuć brak", "brak")]
    [InlineData("rzuć żółw(\"Ala\")", "żółw 'Ala'")]
    public void UncaughtThrow_IsRuntimeErrorWithPosition(string statement, string value)
    {
        ProgramRun run = RunFailing(
            $"start {{ np(10) {statement} }}",
            $"Błąd wykonania (linia 1, kol. 16): Nieobsłużony błąd: {value}");

        Assert.Single(run.Drawing.Lines);
    }

    [Fact]
    public void UnexpectedException_IsInternalError()
    {
        RunResult result = new ProgramRunner().Run(new BrokenReader(new InvalidOperationException("x")), new World(), TextWriter.Null);

        Assert.Equal(new RunResult(RunStatus.InternalError, "Błąd wewnętrzny: x", Started: false), result);
    }

    [Fact]
    public void IoException_IsPassedToCaller() =>
        Assert.Throws<IOException>(() =>
            new ProgramRunner().Run(new BrokenReader(new IOException("x")), new World(), TextWriter.Null));

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

    private sealed class BrokenReader(Exception failure) : TextReader
    {
        public override int Peek() => throw failure;
        public override int Read() => throw failure;
    }
}
