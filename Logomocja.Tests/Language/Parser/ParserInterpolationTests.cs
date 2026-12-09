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
    public void InterpolatedString_UsableInsideLargerExpressions()
    {
        Assert.Equal("(call pisz ($ \"k = \" k))", Tree("pisz($\"k = {k}\")"));
        Assert.Equal("(+ ($ a) \"x\")", Tree("$\"{a}\" + \"x\""));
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


    [Theory]
    [InlineData("$\"a }\"")] 
    [InlineData("$\"{x}}\"")]
    [InlineData("$\"a {x\"")]
    [InlineData("$\"{\"")]
    [InlineData("$\"{}\"")]
    [InlineData("$\"{ }\"")]
    [InlineData("$\"{a b}\"")]
    [InlineData("$\"{1 +}\"")]
    [InlineData("$\"{(1}\"")]
    public void InvalidInterpolation_ThrowsParserException(string source)
    {
        Assert.Throws<ParserException>(() => ParseExpr(source));
    }

    [Fact]
    public void InterpolationError_HasAbsolutePosition()
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr("$\"a {x y} b\""));

        Assert.Equal(new SourcePosition(1, 8), ex.Position);
    }

    [Fact]
    public void StrayClosingBrace_ReportsItsPosition()
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr("$\"ab}\""));

        Assert.Equal(new SourcePosition(1, 5), ex.Position);
    }

    [Fact]
    public void InterpolationError_AfterNewlineInText_HasAbsolutePosition()
    {
        var ex = Assert.Throws<ParserException>(() => ParseExpr("$\"a\n{x y}\""));

        Assert.Equal(new SourcePosition(2, 4), ex.Position);
    }

    [Fact]
    public void LexerErrorInsideBraces_PropagatesAsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseExpr("$\"{x @ y}\""));
    }
}
