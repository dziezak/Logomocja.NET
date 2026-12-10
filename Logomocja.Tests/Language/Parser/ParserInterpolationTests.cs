using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Xunit;
using static Logomocja.Tests.Parsing.ParserTestHelper;

namespace Logomocja.Tests.Parsing;

public sealed class ParserInterpolationTests
{

    [Theory]
    [InlineData("$\"\"", "($)")]
    [InlineData("$\"abc\"", "($ \"abc\")")]
    [InlineData("$\"k = {k}\"", "($ \"k = \" k)")]
    [InlineData("$\"{k}\"", "($ k)")]
    [InlineData("$\"{a}{b}\"", "($ a b)")]
    [InlineData("$\"a {x + 1} b\"", "($ \"a \" (+ x 1) \" b\")")]
    [InlineData("$\"{f(1, 2)}\"", "($ (call f 1 2))")]
    [InlineData("$\"{x.dlugosc()}\"", "($ (call-on x dlugosc))")]
    [InlineData("$\"{a ?? b}\"", "($ (?? a b))")]
    [InlineData("$\"x {a} y {b} z\"", "($ \"x \" a \" y \" b \" z\")")]
    [InlineData("$\"\\{x\\}\"", "($ \"{x}\")")]
    [InlineData("$\"\\{ {x} \\}\"", "($ \"{ \" x \" }\")")]
    [InlineData("$\"{\"tekst\"}\"", "($ \"tekst\")")]
    [InlineData("$\"{f(\"a\")}\"", "($ (call f \"a\"))")]
    [InlineData("$\"a {$\"b {c}\"} d\"", "($ \"a \" ($ \"b \" c) \" d\")")]
    public void ParsesInterpolatedStrings(string source, string expected)
    {
        Assert.Equal(expected, Tree(source));
    }

    [Fact]
    public void PartsAreSplitIntoTextAndExpressions()
    {
        var expr = Assert.IsType<InterpolatedString>(ParseExpr("$\"x {a} y {b} z\""));

        Assert.Equal(5, expr.Parts.Count);
        Assert.Equal("x ", Assert.IsType<TextPart>(expr.Parts[0]).Text);
        Assert.IsType<ExpressionPart>(expr.Parts[1]);
        Assert.Equal(" y ", Assert.IsType<TextPart>(expr.Parts[2]).Text);
        Assert.IsType<ExpressionPart>(expr.Parts[3]);
        Assert.Equal(" z", Assert.IsType<TextPart>(expr.Parts[4]).Text);
    }

    [Fact]
    public void EscapesInTextParts_AreDecoded()
    {
        var expr = Assert.IsType<InterpolatedString>(ParseExpr("$\"a\\nb\\t\\\"c\\\\\""));

        var text = Assert.IsType<TextPart>(Assert.Single(expr.Parts));
        Assert.Equal("a\nb\t\"c\\", text.Text);
    }

    [Fact]
    public void EmptyInterpolation_HasNoParts()
    {
        var expr = Assert.IsType<InterpolatedString>(ParseExpr("$\"\""));
        Assert.Empty(expr.Parts);
    }

    [Fact]
    public void NestedInterpolation_BuildsNestedNodes()
    {
        var outer = Assert.IsType<InterpolatedString>(ParseExpr("$\"a {$\"b {c}\"} d\""));

        Assert.Equal(3, outer.Parts.Count);
        var middle = Assert.IsType<ExpressionPart>(outer.Parts[1]);
        var inner = Assert.IsType<InterpolatedString>(middle.Expression);
        Assert.Equal(2, inner.Parts.Count);
    }

    [Fact]
    public void InterpolatedString_UsableInsideLargerExpressions()
    {
        Assert.Equal("(call pisz ($ \"k = \" k))", Tree("pisz($\"k = {k}\")"));
        Assert.Equal("(+ ($ a) \"x\")", Tree("$\"{a}\" + \"x\""));
        Assert.Equal("(call-on ($ \"a\") dlugosc)", Tree("$\"a\".dlugosc()"));
    }


    [Fact]
    public void InterpolatedString_HasPositionOfDollarSign()
    {
        Assert.Equal(new SourcePosition(1, 3), ParseExpr("  $\"a\"").Position);
    }

    [Fact]
    public void InnerExpression_HasAbsolutePosition()
    {
        var expr = Assert.IsType<InterpolatedString>(ParseExpr("$\"a {x} b\""));
        var part = Assert.IsType<ExpressionPart>(expr.Parts[1]);

        Assert.Equal(new SourcePosition(1, 6), part.Expression.Position);
    }

    [Fact]
    public void InnerExpression_PositionIsShiftedByTokenOffset()
    {
        var expr = Assert.IsType<InterpolatedString>(ParseExpr("   $\"{x}\""));
        var part = Assert.IsType<ExpressionPart>(Assert.Single(expr.Parts));

        Assert.Equal(new SourcePosition(1, 7), part.Expression.Position);
    }

    [Fact]
    public void TokenAfterInterpolatedString_HasCorrectPosition()
    {
        var expr = Assert.IsType<BinaryExpression>(ParseExpr("$\"{x}\" + y"));

        Assert.Equal(new SourcePosition(1, 8), expr.Position);
    }

    [Fact]
    public void StatementAfterInterpolatedString_HasCorrectPosition()
    {
        Block block = ParseBlockText("{\n pisz($\"a {x}\")\n k <- 1\n}");

        Assert.Equal(2, block.Statements.Count);
        Assert.Equal(new SourcePosition(3, 2), block.Statements[1].Position);
    }


    [Theory]
    [InlineData("$\"{}\"")]
    [InlineData("$\"{ }\"")]
    [InlineData("$\"{a b}\"")]
    [InlineData("$\"{1 +}\"")]
    [InlineData("$\"{(1}\"")]
    public void InvalidExpressionInBraces_ThrowsParserException(string source)
    {
        Assert.Throws<ParserException>(() => ParseExpr(source));
    }

    [Theory]
    [InlineData("$\"{}\"", 1, 4)]
    [InlineData("$\"a {x y} b\"", 1, 8)]
    [InlineData("$\"{a b}\"", 1, 6)]
    [InlineData("$\"{1 +}\"", 1, 7)]
    public void InvalidExpressionInBraces_ReportsAbsolutePosition(string source, int line, int column)
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr(source));

        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void InterpolationError_AfterNewlineInText_HasAbsolutePosition()
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr("$\"a\n{x y}\""));

        Assert.Equal(new SourcePosition(2, 4), ex.Position);
    }


    [Theory]
    [InlineData("$\"a }\"")]
    [InlineData("$\"{x}}\"")]
    [InlineData("$\"a {x\"")]
    [InlineData("$\"{\"")]
    [InlineData("$\"abc")]
    [InlineData("$\"{x}")]
    [InlineData("$\"a\\q\"")]
    [InlineData("$x")]
    public void MalformedInterpolation_ThrowsLexerException(string source)
    {
        Assert.Throws<LexerException>(() => ParseExpr(source));
    }

    [Theory]
    [InlineData("$\"a }\"", 1, 5)]
    [InlineData("$\"{x}}\"", 1, 6)]
    [InlineData("$\"abc", 1, 1)]
    [InlineData("$\"a {x\"", 1, 7)]
    [InlineData("$\"{\"", 1, 4)]
    [InlineData("$\"a\\q\"", 1, 4)]
    public void MalformedInterpolation_ReportsExpectedPosition(string source, int line, int column)
    {
        var ex = Assert.Throws<LexerException>(() => ParseExpr(source));

        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void LexerErrorInsideBraces_PropagatesAsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseExpr("$\"{x @ y}\""));
    }
}
