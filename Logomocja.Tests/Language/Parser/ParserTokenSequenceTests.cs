using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Logomocja.Tests.TestMocks;
using static Logomocja.Language.Lexing.TokenType;

namespace Logomocja.Tests.Language.Parser;

public sealed class ParserTokenSequenceTests
{
    private static (TokenType, object?) Id(string name) => (Identifier, name);
    private static (TokenType, object?) Num(int value) => (Number, (decimal)value);
    private static (TokenType, object?) T(TokenType type) => (type, null);

    private static Block ParseBlock(params (TokenType, object?)[] body)
    {
        Block? block = new Logomocja.Language.Parsing.Parser(new ListTokenSource([T(LBrace), .. body, T(RBrace)])).TryParseBlock();
        Assert.NotNull(block);
        return block;
    }

    private static Statement ParseStatement(params (TokenType, object?)[] body) => Assert.Single(ParseBlock(body).Statements);

    private static void Fails(int tokenNumber, string description, params (TokenType, object?)[] body)
    {
        var ex = Assert.Throws<ParserException>(() => ParseBlock(body));
        Assert.Equal($"Błąd składni (linia 1, kol. {tokenNumber}): {description}", ex.Message);
    }

    [Fact]
    public void Program_WithProcedureAndMain()
    {
        var parser = new Logomocja.Language.Parsing.Parser(new ListTokenSource(
            T(Oto), Id("f"), T(LParen), Id("a"), T(Comma), Id("b"), T(RParen), T(LBrace), T(RBrace),
            T(Start), T(LBrace), T(RBrace)));

        ProgramNode program = parser.ParseProgram();

        ProcedureDefinition procedure = Assert.Single(program.Procedures);
        Assert.Equal("f", procedure.Name);
        Assert.Equal(["a", "b"], procedure.Parameters);
        Assert.Empty(program.Main.Statements);
    }

    [Fact]
    public void Expression_PriorityIsSetByParserNotByTokens()
    {
        // 1 + 2 * 3 < 4 oraz nie prawda lub fałsz
        var parser = new Logomocja.Language.Parsing.Parser(new ListTokenSource(
            Num(1), T(Plus), Num(2), T(Star), Num(3), T(Less), Num(4), T(Oraz), T(Nie), (Bool, true), T(Lub), (Bool, false)));

        Assert.Equal(
            "(lub (oraz (< (+ 1 (* 2 3)) 4) (nie prawda)) fałsz)",
            AstPrinter.Inline(parser.ParseSingleExpression()));
    }

    [Theory]
    [InlineData(Dot, false)]
    [InlineData(NullConditionalDot, true)]
    public void MemberAssignment_HasTargetNameAndValue(TokenType dot, bool isNullConditional)
    {
        var s = Assert.IsType<MemberAssignmentStatement>(
            ParseStatement(Id("a"), T(dot), Id("pos"), T(Assign), Num(5)));

        Assert.Equal(isNullConditional, s.Target.IsNullConditional);
        Assert.Equal("pos", s.Target.Name);
        Assert.Equal("a", AstPrinter.Inline(s.Target.Target));
        Assert.Equal("5", AstPrinter.Inline(s.Value));
    }

    [Fact]
    public void MemberAssignment_TargetCanBeChain()
    {
        var s = Assert.IsType<MemberAssignmentStatement>(
            ParseStatement(Id("f"), T(LParen), T(RParen), T(Dot), Id("a"), T(Dot), Id("pos"), T(Assign), Num(5)));

        Assert.Equal("(member (call f) a)", AstPrinter.Inline(s.Target.Target));
    }

    [Theory]
    [InlineData(Dot, false)]
    [InlineData(NullConditionalDot, true)]
    public void RunBlock_KeepsKindOfDot(TokenType dot, bool isNullConditional)
    {
        var s = Assert.IsType<RunStatement>(
            ParseStatement(Id("a"), T(dot), T(Run), T(LParen), T(RParen), T(LBrace), T(RBrace)));

        Assert.Equal(isNullConditional, s.IsNullConditional);
    }

    [Fact]
    public void Interpolation_IsBuiltFromTextAndExpressionTokens()
    {
        var parser = new Logomocja.Language.Parsing.Parser(new ListTokenSource(
            T(InterpolatedStringStart), (InterpolatedStringText, "a"), T(LBrace), Num(1), T(RBrace), T(InterpolatedStringEnd)));

        Assert.Equal("($ \"a\" 1)", AstPrinter.Inline(parser.ParseSingleExpression()));
    }

    [Fact]
    public void MissingValue_SaysWhatWasExpectedAndFound()
    {
        Fails(4, "Oczekiwano wyrażenia po '<-', a znaleziono '}'.", Id("x"), T(Assign));
        Fails(6, "Oczekiwano wyrażenia po '<-', a znaleziono '}'.", Id("a"), T(Dot), Id("pos"), T(Assign));
        Fails(6, "Oczekiwano wyrażenia po operatorze '+', a znaleziono '*'.", Id("x"), T(Assign), Num(1), T(Plus), T(Star));
    }

    [Fact]
    public void WrongTokenAfterIdentifierOrMember_IsReported()
    {
        Fails(3, "Oczekiwano '<-', '(', '.' lub '?.' po identyfikatorze, a znaleziono liczba 5.", Id("x"), Num(5));
        Fails(4, "Oczekiwano nazwy metody lub właściwości, a znaleziono liczba 5.", Id("a"), T(Dot), Num(5));
        Fails(
            5,
            "Odczyt właściwości nie jest instrukcją. Oczekiwano '<-' lub wywołania metody, a znaleziono '}'.",
            Id("a"), T(Dot), Id("pos"));
        Fails(
            5,
            "Odczyt właściwości nie jest instrukcją. Oczekiwano '<-' lub wywołania metody, a znaleziono '}'.",
            Id("a"), T(NullConditionalDot), Id("pos"));
        Fails(6, "Oczekiwano wyrażenia po '<-', a znaleziono '}'.", Id("a"), T(NullConditionalDot), Id("pos"), T(Assign));
    }

    [Fact]
    public void InterpolationWithWrongToken_IsReported() =>
        Fails(
            5,
            "Oczekiwano tekstu, '{' lub zamykającego '\"', a znaleziono ','.",
            Id("x"), T(Assign), T(InterpolatedStringStart), T(Comma));

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Nesting_IsCheckedAgainstOptions(int depth)
    {
        IEnumerable<(TokenType, object?)> tokens =
            [.. Enumerable.Repeat(T(LParen), depth - 1), Num(1), .. Enumerable.Repeat(T(RParen), depth - 1)];
        var parser = new Logomocja.Language.Parsing.Parser(new ListTokenSource(tokens.ToArray()), new ParserOptions(MaxNesting: 3));

        if (depth <= 3)
        {
            Assert.Equal("1", AstPrinter.Inline(parser.ParseSingleExpression()));
            return;
        }

        var ex = Assert.Throws<ParserException>(() => parser.ParseSingleExpression());
        Assert.Equal("Błąd składni (linia 1, kol. 4): Przekroczono maksymalne zagnieżdżenie (3).", ex.Message);
    }

    [Fact]
    public void Nesting_DoesNotGrowInSequence()
    {
        var body = Enumerable.Repeat(
            new[] { T(Powtórz), T(LParen), Num(1), T(RParen), T(LBrace), T(RBrace) }, 50).SelectMany(t => t);
        var parser = new Logomocja.Language.Parsing.Parser(
            new ListTokenSource([T(LBrace), .. body, T(RBrace)]), new ParserOptions(MaxNesting: 3));

        Assert.Equal(50, parser.TryParseBlock()!.Statements.Count);
    }
}
