using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Xunit;

namespace Logomocja.Tests.Parsing;

public static class ParserTestHelper
{
    public static Parser Create(string source) => new(new Lexer(new StringReader(source)));

    public static Expression ParseExpr(string source) => Create(source).ParseSingleExpression();

    public static string Tree(string source) => AstPrinter.Inline(ParseExpr(source));

    public static Block ParseBlockText(string source) => Create(source).TryParseBlock();

    public static Statement ParseSingleStatement(string source) => Assert.Single(ParseBlockText("{ " + source + " }").Statements);

    public static ProgramNode ParseProgramText(string source) => Create(source).ParseProgram();
}
