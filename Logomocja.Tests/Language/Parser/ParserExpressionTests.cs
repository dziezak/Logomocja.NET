using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Xunit;
using static Logomocja.Tests.Parsing.ParserTestHelper;

namespace Logomocja.Tests.Parsing;

public sealed class ParserExpressionsTests
{
    [Theory]
    [InlineData("42", "42")]
    [InlineData("3.14", "3.14")]
    [InlineData("0", "0")]
    [InlineData("\"Ala\"", "\"Ala\"")]
    [InlineData("prawda", "prawda")]
    [InlineData("fałsz", "fałsz")]
    [InlineData("brak", "brak")]
    [InlineData("x", "x")]
    [InlineData("(x)", "x")]
    [InlineData("((1))", "1")]
    public void ParsesPrimaryExpressions(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Fact]
    public void LiteralNodes_HaveExpectedTypesAndValues()
    {
        Assert.Equal(3.14m, Assert.IsType<NumberLiteral>(ParseExpr("3.14")).Value);
        Assert.Equal("Ala", Assert.IsType<StringLiteral>(ParseExpr("\"Ala\"")).Value);
        Assert.True(Assert.IsType<BooleanLiteral>(ParseExpr("prawda")).Value);
        Assert.False(Assert.IsType<BooleanLiteral>(ParseExpr("fałsz")).Value);
        Assert.IsType<NullLiteral>(ParseExpr("brak"));
        Assert.Equal("x", Assert.IsType<IdentifierExpression>(ParseExpr("x")).Name);
    }

    [Theory]
    [InlineData("1 + 2 * 3", "(+ 1 (* 2 3))")]
    [InlineData("(1 + 2) * 3", "(* (+ 1 2) 3)")]
    [InlineData("1 - 2 - 3", "(- (- 1 2) 3)")]
    [InlineData("8 / 4 / 2", "(/ (/ 8 4) 2)")]
    [InlineData("a + b * c - d / e % f", "(- (+ a (* b c)) (% (/ d e) f))")]
    [InlineData("a lub b oraz c", "(lub a (oraz b c))")]
    [InlineData("a oraz b lub c", "(lub (oraz a b) c)")]
    [InlineData("a lub b lub c", "(lub (lub a b) c)")]
    [InlineData("nie a oraz b", "(oraz (nie a) b)")]
    [InlineData("nie a = b", "(nie (= a b))")]
    [InlineData("a + 1 < b * 2", "(< (+ a 1) (* b 2))")]
    [InlineData("a = b oraz c <> d", "(oraz (= a b) (<> c d))")]
    public void RespectsPrecedenceAndAssociativity(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Theory]
    [InlineData("a = b", "(= a b)")]
    [InlineData("a <> b", "(<> a b)")]
    [InlineData("a < b", "(< a b)")]
    [InlineData("a > b", "(> a b)")]
    [InlineData("a <= b", "(<= a b)")]
    [InlineData("a >= b", "(>= a b)")]
    public void ParsesAllComparisonOperators(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Theory]
    [InlineData("-x", "(neg x)")]
    [InlineData("-x * 2", "(* (neg x) 2)")]
    [InlineData("1 - -2", "(- 1 (neg 2))")]
    [InlineData("2 * -3", "(* 2 (neg 3))")]
    [InlineData("a ?? b", "(?? a b)")]
    [InlineData("a ?? b ?? c", "(?? (?? a b) c)")]
    [InlineData("a ?? -1", "(?? a (neg 1))")]
    [InlineData("-x ?? y", "(neg (?? x y))")]
    [InlineData("a ?? b + 1", "(+ (?? a b) 1)")]
    public void ParsesUnaryAndNullCoalescing(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Theory]
    [InlineData("f()", "(call f)")]
    [InlineData("f(1)", "(call f 1)")]
    [InlineData("f(1, 2)", "(call f 1 2)")]
    [InlineData("f(1 + 2, g(3))", "(call f (+ 1 2) (call g 3))")]
    [InlineData("x.m()", "(call-on x m)")]
    [InlineData("x.m(1, 2)", "(call-on x m 1 2)")]
    [InlineData("x.a(1).b()", "(call-on (call-on x a 1) b)")]
    [InlineData("x?.m()", "(call? x m)")]
    [InlineData("t?.na(i) ?? -1", "(?? (call? t na i) (neg 1))")]
    [InlineData("x.a()?.b().c()", "(call-on (call? (call-on x a) b) c)")]
    [InlineData("f(1).g()", "(call-on (call f 1) g)")]
    [InlineData("(a + b).m()", "(call-on (+ a b) m)")]
    [InlineData("1 + x.m()", "(+ 1 (call-on x m))")]
    public void ParsesCallsAndChains(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Fact]
    public void NullConditionalFlag_IsSetOnlyForQuestionDot()
    {
        var plain = Assert.IsType<CallExpression>(ParseExpr("x.m()"));
        var conditional = Assert.IsType<CallExpression>(ParseExpr("x?.m()"));
        var free = Assert.IsType<CallExpression>(ParseExpr("f()"));

        Assert.False(plain.IsNullConditional);
        Assert.True(conditional.IsNullConditional);
        Assert.False(free.IsNullConditional);
        Assert.Null(free.Target);
        Assert.NotNull(plain.Target);
    }

    [Fact]
    public void BinaryExpression_HasPositionOfOperator()
    {
        var expr = Assert.IsType<BinaryExpression>(ParseExpr("1 + 2"));
        Assert.Equal(new SourcePosition(1, 3), expr.Position);
    }

    [Fact]
    public void UnaryExpression_HasPositionOfOperator()
    {
        var expr = Assert.IsType<UnaryExpression>(ParseExpr("  -x"));
        Assert.Equal(new SourcePosition(1, 3), expr.Position);
    }

    [Fact]
    public void FreeCall_HasPositionOfName_AndMethodCallHasPositionOfMethodName()
    {
        Assert.Equal(new SourcePosition(1, 1), ParseExpr("f(1)").Position);
        Assert.Equal(new SourcePosition(1, 3), ParseExpr("x.np(1)").Position);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1 +")]
    [InlineData("+ 1")]
    [InlineData("* 2")]
    [InlineData(")")]
    [InlineData("(1")]
    [InlineData("()")]
    [InlineData("a < b < c")]
    [InlineData("a = b = c")]
    [InlineData("1 2")]
    [InlineData("x.")]
    [InlineData("x.1")]
    [InlineData("x?.")]
    [InlineData("x.(1)")]
    [InlineData("x.m")]
    [InlineData("f(1,")]
    [InlineData("f(1 2)")]
    [InlineData("f(,)")]
    [InlineData("f(1,)")]
    [InlineData("--1")]
    [InlineData("nie")]
    [InlineData("a ??")]
    [InlineData("a lub")]
    [InlineData("a oraz")]
    [InlineData("start")]
    public void InvalidExpressions_ThrowParserException(string source)
    {
        Assert.Throws<ParserException>(() => ParseExpr(source));
    }

    [Theory]
    [InlineData("1 +", 1, 4)]
    [InlineData("(1", 1, 3)]
    [InlineData("a < b < c", 1, 7)]
    [InlineData("1 2", 1, 3)]
    [InlineData("x.", 1, 3)]
    [InlineData("f(1 2)", 1, 5)]
    [InlineData("--1", 1, 2)]
    [InlineData(")", 1, 1)]
    public void InvalidExpressions_ReportExpectedPosition(string source, int line, int column)
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr(source));
        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void LexerError_PropagatesAsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseExpr("1 + @"));
    }
}
