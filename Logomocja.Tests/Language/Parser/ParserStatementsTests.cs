using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Xunit;
using static Logomocja.Tests.Parsing.ParserTestHelper;

namespace Logomocja.Tests.Parsing;

public sealed class ParserStatementsTests
{

    [Fact]
    public void EmptyBlock_HasNoStatements()
    {
        Block block = ParseBlockText("{ }");

        Assert.Empty(block.Statements);
        Assert.Equal(new SourcePosition(1, 1), block.Position);
    }

    [Fact]
    public void StatementsWithoutSeparators_AreSplitByTokens()
    {
        Block block = ParseBlockText("{\n  a <- b\n  f(1)\n  x.np(2)\n}");

        Assert.Equal(3, block.Statements.Count);
        Assert.IsType<AssignmentStatement>(block.Statements[0]);
        Assert.IsType<CallStatement>(block.Statements[1]);
        Assert.IsType<CallStatement>(block.Statements[2]);
    }


    [Fact]
    public void Assignment_ParsesNameAndValue()
    {
        var s = Assert.IsType<AssignmentStatement>(ParseSingleStatement("x <- 1 + 2"));

        Assert.Equal("x", s.Name);
        Assert.Equal("(+ 1 2)", AstPrinter.Inline(s.Value));
    }

    [Fact]
    public void Assignment_HasPositionOfIdentifier()
    {
        Block block = ParseBlockText("{\n  x <- 1\n}");

        Assert.Equal(new SourcePosition(2, 3), block.Statements[0].Position);
    }

    [Fact]
    public void Assignment_ValueCanBeCallWithChain()
    {
        var s = Assert.IsType<AssignmentStatement>(ParseSingleStatement("w <- pobierz(t, 0)?.na(1) ?? -1"));

        Assert.Equal("(?? (call? (call pobierz t 0) na 1) (neg 1))", AstPrinter.Inline(s.Value));
    }

    [Fact]
    public void FreeCallStatement_HasNoTarget()
    {
        var s = Assert.IsType<CallStatement>(ParseSingleStatement("f(1, 2)"));
        var call = Assert.IsType<CallExpression>(s.Call);

        Assert.Null(call.Target);
        Assert.Equal("f", call.Name);
        Assert.Equal(2, call.Arguments.Count);
    }

    [Fact]
    public void MethodCallStatement_HasIdentifierTarget()
    {
        var s = Assert.IsType<CallStatement>(ParseSingleStatement("x.np(100)"));
        var call = Assert.IsType<CallExpression>(s.Call);

        Assert.Equal("(call-on x np 100)", AstPrinter.Inline(call));
        Assert.NotNull(call.Target);
    }

    [Theory]
    [InlineData("x.a(1).b()", "(call-on (call-on x a 1) b)")]
    [InlineData("x?.a()", "(call? x a)")]
    [InlineData("x.a()?.b()", "(call? (call-on x a) b)")]
    [InlineData("f(1).g(2)", "(call-on (call f 1) g 2)")]
    [InlineData("f().g().h()", "(call-on (call-on (call f) g) h)")]
    public void CallChains_BuildNestedCalls(string source, string expected)
    {
        var s = Assert.IsType<CallStatement>(ParseSingleStatement(source));

        Assert.Equal(expected, AstPrinter.Inline(s.Call));
    }

    [Fact]
    public void RunStatement_ParsesTargetAndBody()
    {
        var s = Assert.IsType<RunStatement>(ParseSingleStatement("x.Run() { np(100) }"));

        Assert.Equal("x", AstPrinter.Inline(s.Target));
        Assert.Single(s.Body.Statements);
    }

    [Fact]
    public void RunStatement_AfterChain_KeepsWholeChainAsTarget()
    {
        var s = Assert.IsType<RunStatement>(ParseSingleStatement("x.a().Run() { }"));

        Assert.Equal("(call-on x a)", AstPrinter.Inline(s.Target));
        Assert.Empty(s.Body.Statements);
    }

    [Fact]
    public void If_WithoutElse()
    {
        var s = Assert.IsType<IfStatement>(ParseSingleStatement("jeżeli (a < 1) { x <- 1 }"));

        Assert.Equal("(< a 1)", AstPrinter.Inline(s.Condition));
        Assert.Single(s.Then.Statements);
        Assert.Null(s.Else);
    }

    [Fact]
    public void If_WithElse()
    {
        var s = Assert.IsType<IfStatement>(
            ParseSingleStatement("jeżeli (a) { x <- 1 } inaczej { x <- 2 f() }"));

        Assert.NotNull(s.Else);
        Assert.Equal(2, s.Else!.Statements.Count);
    }

    [Fact]
    public void ElseIf_IsWrappedInBlockWithSingleIf()
    {
        var s = Assert.IsType<IfStatement>(
            ParseSingleStatement("jeżeli (a) { } inaczej jeżeli (b) { } inaczej { }"));

        var nested = Assert.IsType<IfStatement>(Assert.Single(s.Else!.Statements));
        Assert.Equal("b", AstPrinter.Inline(nested.Condition));
        Assert.NotNull(nested.Else);
        Assert.Empty(nested.Else!.Statements);
    }

    [Fact]
    public void ElseIf_WithoutFinalElse_HasNullElseOnNested()
    {
        var s = Assert.IsType<IfStatement>(
            ParseSingleStatement("jeżeli (a) { } inaczej jeżeli (b) { }"));

        var nested = Assert.IsType<IfStatement>(Assert.Single(s.Else!.Statements));
        Assert.Null(nested.Else);
    }

    [Fact]
    public void If_HasPositionOfKeyword()
    {
        Block block = ParseBlockText("{\n  jeżeli (a) { }\n}");

        Assert.Equal(new SourcePosition(2, 3), block.Statements[0].Position);
    }

    [Fact]
    public void Repeat_ParsesCountAndBody()
    {
        var s = Assert.IsType<RepeatStatement>(ParseSingleStatement("powtórz(4) { x.np(1) }"));

        Assert.Equal("4", AstPrinter.Inline(s.Count));
        Assert.Single(s.Body.Statements);
    }

    [Fact]
    public void BreakAndContinue_InsideRepeat_AreParsed()
    {
        var s = Assert.IsType<RepeatStatement>(ParseSingleStatement("powtórz(2) { przerwij kontynuuj }"));

        Assert.IsType<BreakStatement>(s.Body.Statements[0]);
        Assert.IsType<ContinueStatement>(s.Body.Statements[1]);
    }

    [Theory]
    [InlineData("powtórz(1) { jeżeli (a) { kontynuuj } }")]
    [InlineData("powtórz(1) { powtórz(2) { przerwij } przerwij }")]
    [InlineData("powtórz(1) { spróbuj { przerwij } złap (e) { kontynuuj } }")]
    [InlineData("powtórz(1) { jeżeli (a) { } inaczej { przerwij } }")]
    public void BreakAndContinue_InNestedConstructsInsideLoop_AreAllowed(string source)
    {
        ParseBlockText("{ " + source + " }");
    }

    [Fact]
    public void BreakInsideLoopThenBreakAfterLoop_IsRejected()
    {
        Assert.Throws<ParserException>(() => ParseBlockText("{ powtórz(1) { przerwij } przerwij }"));
    }

    [Theory]
    [InlineData("{ przerwij }", 1, 3)]
    [InlineData("{ kontynuuj }", 1, 3)]
    public void BreakAndContinue_OutsideLoop_ReportPosition(string source, int line, int column)
    {
        var ex = Assert.Throws<ParserException>(() => ParseBlockText(source));

        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Theory]
    [InlineData("{ powtórz(1) { } przerwij }")]
    [InlineData("{ powtórz(1) { } kontynuuj }")]
    [InlineData("{ jeżeli (a) { przerwij } }")]
    [InlineData("{ spróbuj { przerwij } złap (e) { } }")]
    [InlineData("{ powtórz(1) { x.Run() { przerwij } } }")]
    [InlineData("{ powtórz(1) { x.Run() { kontynuuj } } }")]
    public void BreakAndContinue_NotDirectlyInLoop_AreRejected(string source)
    {
        Assert.Throws<ParserException>(() => ParseBlockText(source));
    }

    [Fact]
    public void LoopDepth_IsRestoredAfterRunBlock()
    {
        Block block = ParseBlockText("{ powtórz(1) { x.Run() { } przerwij } }");

        Assert.Single(block.Statements);
    }

    [Fact]
    public void Try_ParsesBodyAndHandler()
    {
        var s = Assert.IsType<TryStatement>(
            ParseSingleStatement("spróbuj { x <- f() } złap (e) { pisz(e) }"));

        Assert.Single(s.Body.Statements);
        Assert.Equal("e", s.ErrorName);
        Assert.Single(s.Handler.Statements);
    }

    [Fact]
    public void Throw_ParsesExpression()
    {
        var s = Assert.IsType<ThrowStatement>(ParseSingleStatement("rzuć \"Błędny indeks\""));

        Assert.Equal("\"Błędny indeks\"", AstPrinter.Inline(s.Value));
    }

    [Fact]
    public void Return_ParsesExpression()
    {
        var s = Assert.IsType<ReturnStatement>(ParseSingleStatement("wynik t?.na(i) ?? -1"));

        Assert.Equal("(?? (call? t na i) (neg 1))", AstPrinter.Inline(s.Value));
    }

    [Theory]
    [InlineData("{ x <- 1")]
    [InlineData("{ 5 }")]
    [InlineData("{ x }")]
    [InlineData("{ x <- }")]
    [InlineData("{ <- 1 }")]
    [InlineData("{ f(1) + 2 }")]
    [InlineData("{ x.np(1) <- 2 }")]
    [InlineData("{ x.a }")]
    [InlineData("{ x.Run { } }")]
    [InlineData("{ x.Run() }")]
    [InlineData("{ jeżeli a { } }")]
    [InlineData("{ jeżeli (a) }")]
    [InlineData("{ jeżeli () { } }")]
    [InlineData("{ jeżeli (a) { } inaczej }")]
    [InlineData("{ inaczej { } }")]
    [InlineData("{ powtórz(3) }")]
    [InlineData("{ powtórz { } }")]
    [InlineData("{ powtórz() { } }")]
    [InlineData("{ spróbuj { } }")]
    [InlineData("{ spróbuj { } złap { } }")]
    [InlineData("{ spróbuj { } złap () { } }")]
    [InlineData("{ spróbuj { } złap (e) }")]
    [InlineData("{ złap (e) { } }")]
    [InlineData("{ rzuć }")]
    [InlineData("{ wynik }")]
    [InlineData("{ start { } }")]
    [InlineData("{ oto f() { } }")]
    public void InvalidStatements_ThrowParserException(string source)
    {
        Assert.Throws<ParserException>(() => ParseBlockText(source));
    }

    [Theory]
    [InlineData("{ x <- 1", 1, 9)]
    [InlineData("{ 5 }", 1, 3)]
    [InlineData("{ rzuć }", 1, 8)]
    [InlineData("{ wynik }", 1, 9)]
    public void InvalidStatements_ReportExpectedPosition(string source, int line, int column)
    {
        var ex = Assert.Throws<ParserException>(() => ParseBlockText(source));

        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void ParseBlock_WithoutOpeningBrace_ReturnsNull()
    {
        Assert.Null(ParseBlockText("x <- 1 }"));
    }

    [Fact]
    public void LexerError_InsideStatement_PropagatesAsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseBlockText("{ x <- 007 }"));
    }

    [Fact]
    public void RunStatement_WithPlainDot_IsNotNullConditional()
    {
        var s = Assert.IsType<RunStatement>(ParseSingleStatement("x.Run() { }"));

        Assert.False(s.IsNullConditional);
    }

    [Fact]
    public void RunStatement_WithQuestionDot_IsNullConditional()
    {
        var s = Assert.IsType<RunStatement>(ParseSingleStatement("x?.Run() { np(1) }"));

        Assert.True(s.IsNullConditional);
        Assert.Equal("x", AstPrinter.Inline(s.Target));
        Assert.Single(s.Body.Statements);
    }

    [Theory]
    [InlineData("x.a()?.Run() { }", "(call-on x a)", true)]
    [InlineData("x?.a().Run() { }", "(call? x a)", false)]
    public void RunStatement_NullConditionalFlag_DependsOnlyOnTheDotBeforeRun(
        string source, string expectedTarget, bool expectedFlag)
    {
        var s = Assert.IsType<RunStatement>(ParseSingleStatement(source));

        Assert.Equal(expectedTarget, AstPrinter.Inline(s.Target));
        Assert.Equal(expectedFlag, s.IsNullConditional);
    }

    [Fact]
    public void BreakInsideNullConditionalRun_IsStillRejected()
    {
        Assert.Throws<ParserException>(() =>
            ParseBlockText("{ powtórz(1) { x?.Run() { przerwij } } }"));
    }

    [Theory]
    [InlineData("k = 10", 5, "Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono '='.")]
    [InlineData("k <- 10 k = k + 1", 13, "Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono '='.")]
    [InlineData("a.pos = pos(1, 2)", 9, "Odczyt właściwości nie jest instrukcją. Oczekiwano '<-' lub wywołania metody, a znaleziono '='.")]
    [InlineData("jeżeli (x <- 5) { }", 13, "Oczekiwano ')', a znaleziono '<-'.")]
    [InlineData("powtórz (i <- 3) { }", 14, "Oczekiwano ')', a znaleziono '<-'.")]
    [InlineData("np(x <- 1)", 8, "Oczekiwano ')', a znaleziono '<-'.")]
    [InlineData("x <- y <- 1", 10, "Oczekiwano instrukcji, a znaleziono '<-'.")]
    public void AssignmentConfusedWithComparison_IsSyntaxError(string source, int column, string description)
    {
        var ex = Assert.Throws<ParserException>(() => ParseBlockText("{ " + source + " }"));

        Assert.Equal($"Błąd składni (linia 1, kol. {column}): {description}", ex.Message);
    }

    [Fact]
    public void ComparisonOnTheRightOfAssignment_IsStoredAsLogicalValue() =>
        Assert.Equal(
            "(= y 5)",
            AstPrinter.Inline(Assert.IsType<AssignmentStatement>(ParseSingleStatement("x <- y = 5")).Value));
}
