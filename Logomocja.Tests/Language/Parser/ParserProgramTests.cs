using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Xunit;
using static Logomocja.Tests.Parsing.ParserTestHelper;

namespace Logomocja.Tests.Parsing;

public sealed class ParserProgramTests
{

    [Fact]
    public void MinimalProgram_HasNoProceduresAndEmptyMain()
    {
        ProgramNode program = ParseProgramText("start { }");

        Assert.Empty(program.Procedures);
        Assert.Empty(program.Main.Statements);
        Assert.Equal(new SourcePosition(1, 1), program.Position);
    }

    [Fact]
    public void Procedure_ParsesNameParametersAndBody()
    {
        ProgramNode program = ParseProgramText("oto suma(a, b) { wynik a + b }\nstart { }");

        ProcedureDefinition proc = Assert.Single(program.Procedures);
        Assert.Equal("suma", proc.Name);
        Assert.Equal(new[] { "a", "b" }, proc.Parameters);
        Assert.IsType<ReturnStatement>(Assert.Single(proc.Body.Statements));
        Assert.Equal(new SourcePosition(1, 1), proc.Position);
    }

    [Theory]
    [InlineData("oto f() { }\nstart { }", 0)]
    [InlineData("oto f(a) { }\nstart { }", 1)]
    [InlineData("oto f(a, b, c) { }\nstart { }", 3)]
    public void Procedure_ParameterCount(string source, int expected)
    {
        ProgramNode program = ParseProgramText(source);

        Assert.Equal(expected, Assert.Single(program.Procedures).Parameters.Count);
    }

    [Fact]
    public void MultipleProcedures_KeepSourceOrder()
    {
        ProgramNode program = ParseProgramText("oto a() { }\noto b() { }\noto c() { }\nstart { }");

        Assert.Equal(new[] { "a", "b", "c" }, program.Procedures.Select(p => p.Name));
    }

    [Fact]
    public void BreakInsideProcedureLoop_IsAllowed()
    {
        ProgramNode program = ParseProgramText("oto f() { powtórz(3) { przerwij } }\nstart { }");

        Assert.Single(program.Procedures);
    }

    [Fact]
    public void LoopDepth_DoesNotLeakFromProcedureToMain()
    {
        Assert.Throws<ParserException>(() => ParseProgramText("oto f() { powtórz(1) { } }\nstart { przerwij }"));
    }

    [Fact]
    public void PrintsWholeProgramTree()
    {
        ProgramNode program = ParseProgramText(
            "oto f(x) { wynik x + 1 }\nstart { a <- 1\n powtórz(2) { przerwij } }");

        string expected = """
            (program
              (proc f (x)
                (block
                  (return (+ x 1))))
              (start
                (block
                  (assign a 1)
                  (repeat 2
                    (block
                      (break))))))
            """.ReplaceLineEndings("\n");

        Assert.Equal(expected, AstPrinter.Print(program));
    }

    private const string TurtleProgram = """
        start {
            a <- żółw("Stefan")
            y <- żółw("Felek", x)
            z <- żółw("Felek1", pos(5, 6), heading, Kolor(0, 0, 0))

            spróbuj
            {
                x <- GetŻółw("Stefan")
            }
            złap(e){
                pisz(e)
            }

            x.np(100)
            x.Run()
            {
                np(100)
            }

            k <- 10
            pisz($"k = {k}")
        }
        """;

    [Fact]
    public void TurtleExample_ParsesToExpectedStatementKinds()
    {
        ProgramNode program = ParseProgramText(TurtleProgram);

        Type[] kinds = program.Main.Statements.Select(s => s.GetType()).ToArray();
        Assert.Equal(
            new[]
            {
                typeof(AssignmentStatement),
                typeof(AssignmentStatement),
                typeof(AssignmentStatement),
                typeof(TryStatement),
                typeof(CallStatement),
                typeof(RunStatement),
                typeof(AssignmentStatement),
                typeof(CallStatement),
            },
            kinds
        );
    }

    [Fact]
    public void TurtleExample_ParsesDetails()
    {
        ProgramNode program = ParseProgramText(TurtleProgram);
        var statements = program.Main.Statements;

        var z = Assert.IsType<AssignmentStatement>(statements[2]);
        Assert.Equal(
            "(call żółw \"Felek1\" (call pos 5 6) heading (call Kolor 0 0 0))",
            AstPrinter.Inline(z.Value)
        );

        var tryStatement = Assert.IsType<TryStatement>(statements[3]);
        Assert.Equal("e", tryStatement.ErrorName);

        var print = Assert.IsType<CallStatement>(statements[7]);
        var call = Assert.IsType<CallExpression>(print.Call);
        var interpolated = Assert.IsType<InterpolatedString>(Assert.Single(call.Arguments));
        Assert.Equal(2, interpolated.Parts.Count);
    }

    [Fact]
    public void ProgramWithComments_ParsesNormally()
    {
        ProgramNode program = ParseProgramText("# nagłówek #\nstart { # komentarz #\n x <- 1 }");
        var statement = Assert.IsType<AssignmentStatement>(Assert.Single(program.Main.Statements));

        Assert.Equal("x", statement.Name);
        Assert.Equal(new SourcePosition(2, 1), program.Position);
        Assert.Equal(new SourcePosition(3, 2), statement.Position);

        Assert.Single(program.Main.Statements);
    }

    [Fact]
    public void CommentContainingCodeAndKeywords_IsIgnored()
    {
        ProgramNode program = ParseProgramText("start { # przerwij } oto f() { # x <- 1 }");

        var statement = Assert.IsType<AssignmentStatement>(Assert.Single(program.Main.Statements));
        Assert.Equal("x", statement.Name);
    }

    [Theory]
    [InlineData("")] 
    [InlineData("oto f() { }")] 
    [InlineData("start")]
    [InlineData("start { }\nx <- 1")]
    [InlineData("start { }\nstart { }")]
    [InlineData("start { }\noto f() { }")]
    [InlineData("start { } }")]
    [InlineData("start { ")]
    [InlineData("x <- 1")] 
    [InlineData("oto { }\nstart { }")]
    [InlineData("oto f { }\nstart { }")]
    [InlineData("oto f(a { }\nstart { }")]
    [InlineData("oto f(a,) { }\nstart { }")]
    [InlineData("oto f(,a) { }\nstart { }")]
    [InlineData("oto f(a b) { }\nstart { }")]
    [InlineData("oto f(1) { }\nstart { }")]
    [InlineData("oto f(\"a\") { }\nstart { }")]
    [InlineData("oto f() \nstart { }")]
    [InlineData("oto start() { }\nstart { }")]
    [InlineData("oto f() { przerwij }\nstart { }")]
    public void InvalidPrograms_ThrowParserException(string source)
    {
        Assert.Throws<ParserException>(() => ParseProgramText(source));
    }

    [Theory]
    [InlineData("", 1, 1)]
    [InlineData("start { }\nx", 2, 1)]
    [InlineData("oto f() { }", 1, 12)]
    [InlineData("start { ", 1, 9)]
    public void InvalidPrograms_ReportExpectedPosition(string source, int line, int column)
    {
        var ex = Assert.Throws<ParserException>(() => ParseProgramText(source));

        Assert.Equal(new SourcePosition(line, column), ex.Position);
    }

    [Fact]
    public void LexerError_PropagatesAsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseProgramText("start { x <- @ }"));
    }

    [Fact]
    public void UnterminatedComment_InProgram_ThrowsLexerException()
    {
        Assert.Throws<LexerException>(() => ParseProgramText("start { # bez końca\n x <- 1 }"));
    }
}
