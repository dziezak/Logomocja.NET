using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Xunit;

namespace Logomocja.Tests.Language.Ast;

public sealed class AstPrinterTests
{
    private static readonly SourcePosition Pos = new(1, 1);

    [Theory]
    [InlineData(42, "42")]
    [InlineData(3.14, "3.14")]
    public void Inline_NumberLiteral_FormatsInvariant(decimal value, string expected)
    {
        var node = new NumberLiteral(value, Pos);
        Assert.Equal(expected, AstPrinter.Inline(node));
    }

    [Fact]
    public void Inline_BasicLiteralsAndIdentifiers_FormatsCorrectly()
    {
        Assert.Equal("\"hej\"", AstPrinter.Inline(new StringLiteral("hej", Pos)));
        Assert.Equal("prawda", AstPrinter.Inline(new BooleanLiteral(true, Pos)));
        Assert.Equal("fałsz", AstPrinter.Inline(new BooleanLiteral(false, Pos)));
        Assert.Equal("brak", AstPrinter.Inline(new NullLiteral(Pos)));
        Assert.Equal("bok", AstPrinter.Inline(new IdentifierExpression("bok", Pos)));
    }

    [Fact]
    public void Inline_UnaryAndBinaryExpressions_FormatsPrefixSExpressions()
    {
        var expr = new BinaryExpression(
            new UnaryExpression(UnaryOperator.Negate, new NumberLiteral(5, Pos), Pos),
            BinaryOperator.Add,
            new BinaryExpression(
                new IdentifierExpression("x", Pos),
                BinaryOperator.Multiply,
                new NumberLiteral(2, Pos),
                Pos),
            Pos);

        Assert.Equal("(+ (neg 5) (* x 2))", AstPrinter.Inline(expr));
    }

    [Fact]
    public void Inline_CallExpressions_DistinguishesPlainDotAndNullConditional()
    {
        var target = new IdentifierExpression("ż", Pos);
        var arg = new NumberLiteral(10, Pos);

        var plain = new CallExpression(null, "np", [arg], Pos);
        var onTarget = new CallExpression(target, "np", [arg], Pos);
        var nullSafe = new NullableCallExpression(target, "pozycja", [], Pos);

        Assert.Equal("(call np 10)", AstPrinter.Inline(plain));
        Assert.Equal("(call-on ż np 10)", AstPrinter.Inline(onTarget));
        Assert.Equal("(call? ż pozycja)", AstPrinter.Inline(nullSafe));
    }

    [Fact]
    public void Inline_InterpolatedString_FormatsTextAndExpressionParts()
    {
        var interpolated = new InterpolatedString(
            [
                new TextPart("x = "),
                new ExpressionPart(new IdentifierExpression("x", Pos)),
                new TextPart("!"),
            ],
            Pos);

        Assert.Equal("($ \"x = \" x \"!\")", AstPrinter.Inline(interpolated));
    }

    [Fact]
    public void Print_FullProgramWithProcedureAndControlFlow_FormatsIndentedTree()
    {
        var proc = new ProcedureDefinition(
            "kwadrat",
            ["bok"],
            new Block(
                [
                    new RepeatStatement(
                        new NumberLiteral(4, Pos),
                        new Block(
                            [
                                new CallStatement(
                                    new CallExpression(null, "np", [new IdentifierExpression("bok", Pos)], Pos),
                                    Pos),
                                new BreakStatement(Pos),
                                new ContinueStatement(Pos),
                            ],
                            Pos),
                        Pos),
                    new ReturnStatement(new NullLiteral(Pos), Pos),
                ],
                Pos),
            Pos);

        var main = new Block(
            [
                new AssignmentStatement("x", new NumberLiteral(10, Pos), Pos),
                new IfStatement(
                    new BinaryExpression(new IdentifierExpression("x", Pos), BinaryOperator.Greater, new NumberLiteral(0, Pos), Pos),
                    new Block([new ThrowStatement(new StringLiteral("err", Pos), Pos)], Pos),
                    new Block([], Pos),
                    Pos),
                new RunStatement(
                    new IdentifierExpression("ala", Pos),
                    new Block([], Pos),
                    IsNullConditional: true,
                    Pos),
                new TryStatement(
                    new Block([], Pos),
                    "e",
                    new Block([], Pos),
                    Pos),
            ],
            Pos);

        var program = new ProgramNode([proc], main, Pos);

        string expected = string.Join('\n',
            "(program",
            "  (proc kwadrat (bok)",
            "    (block",
            "      (repeat 4",
            "        (block",
            "          (call np bok)",
            "          (break)",
            "          (continue)))",
            "      (return brak)))",
            "  (start",
            "    (block",
            "      (assign x 10)",
            "      (if (> x 0)",
            "        (block",
            "          (throw \"err\"))",
            "        (block))",
            "      (run? ala",
            "        (block))",
            "      (try",
            "        (block)",
            "        (catch e",
            "          (block))))))");

        Assert.Equal(expected, AstPrinter.Print(program));
    }
    
    [Fact]
    public void Inline_And_Print_MemberAccessAndAssignment_FormatsCorrectly()
    {
        var target = new IdentifierExpression("a", Pos);
        var member = new MemberAccessExpression(target, "pos", IsNullConditional: false, Pos);
        var nullSafeMember = new MemberAccessExpression(target, "pos", IsNullConditional: true, Pos);
        var assignMember = new MemberAssignmentStatement(member, new NumberLiteral(5, Pos), Pos);
        var nullSafeAssignMember = new MemberAssignmentStatement(nullSafeMember, new NumberLiteral(5, Pos), Pos);

        Assert.Equal("(member a pos)", AstPrinter.Inline(member));
        Assert.Equal("(member? a pos)", AstPrinter.Inline(nullSafeMember));
        Assert.Equal("(assign-member (member a pos) 5)", AstPrinter.Print(assignMember));
        Assert.Equal("(assign-member (member? a pos) 5)", AstPrinter.Print(nullSafeAssignMember));
    }
}
