using System.Collections.Concurrent;
using System.Text;
using Logomocja.Language.Lexing;
using Xunit;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerIsolationTests
{
    private const string SampleProgram = """
        # komentarz #
        oto f(a, b) {
            jeżeli (a <= 3.14 oraz nie prawda) {
                wynik t?.na(a) ?? -1
            } inaczej {
                rzuć "błąd\n"
            }
        }
        start {
            x <- 10
            pisz($"k = {x + 2.5}")
            powtórz (4) { przerwij }
        }
        """;

    private static List<Token> Tokenize(string source)
    {
        using var reader = new StringReader(source);
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);
        var tokens = new List<Token>();

        Token token;
        do
        {
            token = lexer.NextToken();
            tokens.Add(token);
        } while (token.Type != TokenType.Eof);

        return tokens;
    }


    [Fact]
    public void TwoLexers_AdvancedAlternately_ProduceCorrectTokens()
    {
        using var reader1 = new StringReader("a <- 1");
        using var reader2 = new StringReader("\"tekst\" 22");
        var lexer1 = new Logomocja.Language.Lexing.Lexer(reader1);
        var lexer2 = new Logomocja.Language.Lexing.Lexer(reader2);

        Assert.Equal(TokenType.Identifier, lexer1.NextToken().Type);
        Assert.Equal("tekst", lexer2.NextToken().Value);
        Assert.Equal(TokenType.Assign, lexer1.NextToken().Type);
        Assert.Equal(22m, lexer2.NextToken().Value);
        Assert.Equal(1m, lexer1.NextToken().Value);
        Assert.Equal(TokenType.Eof, lexer1.NextToken().Type);
        Assert.Equal(TokenType.Eof, lexer2.NextToken().Type);
    }

    [Fact]
    public void ManyLexers_AdvancedInRoundRobin_MatchSequentialRuns()
    {
        string[] sources = Enumerable
            .Range(0, 20)
            .Select(i => $"x{i} <- {i}.5 + \"t{i}\" # c{i} #\n  jeżeli (x{i}) {{ }}")
            .ToArray();

        List<Token>[] expected = sources.Select(Tokenize).ToArray();

        StringReader[] readers = sources.Select(s => new StringReader(s)).ToArray();
        try
        {
            var lexers = readers
                .Select(r => new Logomocja.Language.Lexing.Lexer(r))
                .ToArray();
            List<Token>[] actual = lexers.Select(_ => new List<Token>()).ToArray();
            var finished = new bool[lexers.Length];

            while (finished.Contains(false))
            {
                for (int i = 0; i < lexers.Length; i++)
                {
                    if (finished[i])
                    {
                        continue;
                    }

                    Token token = lexers[i].NextToken();
                    actual[i].Add(token);
                    finished[i] = token.Type == TokenType.Eof;
                }
            }

            for (int i = 0; i < sources.Length; i++)
            {
                Assert.Equal(expected[i], actual[i]);
            }
        }
        finally
        {
            foreach (StringReader reader in readers)
            {
                reader.Dispose();
            }
        }
    }

    [Fact]
    public void Lexers_KeepTheirOwnOptions()
    {
        var strict = new LexerOptions(MaxNumberLength: 5, MaxIdentifierLength: 3, MaxStringLength: 5);
        using var strictReader = new StringReader("abcdef");
        using var defaultReader = new StringReader("abcdef");
        var strictLexer = new Logomocja.Language.Lexing.Lexer(strictReader, strict);
        var defaultLexer = new Logomocja.Language.Lexing.Lexer(defaultReader);

        Assert.Throws<LexerException>(() => strictLexer.NextToken());
        Assert.Equal("abcdef", defaultLexer.NextToken().Value);
    }

    [Fact]
    public void Lexers_KeepTheirOwnStartPositions()
    {
        using var shiftedReader = new StringReader("x");
        using var normalReader = new StringReader("x");
        var shifted = new Logomocja.Language.Lexing.Lexer(
            shiftedReader,
            start: new SourcePosition(5, 10)
        );
        var normal = new Logomocja.Language.Lexing.Lexer(normalReader);

        Assert.Equal(new SourcePosition(5, 10), shifted.NextToken().Position);
        Assert.Equal(new SourcePosition(1, 1), normal.NextToken().Position);
    }


    [Fact]
    public void FailureInOneLexer_DoesNotAffectAnotherOne()
    {
        using var badReader = new StringReader("a @ b");
        using var goodReader = new StringReader("x y z");
        var bad = new Logomocja.Language.Lexing.Lexer(badReader);
        var good = new Logomocja.Language.Lexing.Lexer(goodReader);

        Assert.Equal("a", bad.NextToken().Value);
        Assert.Equal("x", good.NextToken().Value);

        var first = Assert.Throws<LexerException>(() => bad.NextToken());

        Assert.Equal("y", good.NextToken().Value);
        Assert.Equal("z", good.NextToken().Value);
        Assert.Equal(TokenType.Eof, good.NextToken().Type);

        var second = Assert.Throws<LexerException>(() => bad.NextToken());
        Assert.Same(first, second);
    }

    [Fact]
    public void LexersOnDifferentThreads_DoNotInterfere()
    {
        List<Token> expected = Tokenize(SampleProgram);
        var failures = new ConcurrentBag<string>();

        Parallel.For(
            0,
            200,
            new ParallelOptions { MaxDegreeOfParallelism = 8 },
            _ =>
            {
                List<Token> actual = Tokenize(SampleProgram);
                if (!expected.SequenceEqual(actual))
                {
                    failures.Add("Tokeny z wątku różnią się od wzorca.");
                }
            }
        );

        Assert.Empty(failures);
    }

    [Fact]
    public void ParserWithInterpolation_RunsInnerLexerWhileOuterLexerIsActive()
    {
        using var reader = new StringReader("start {\n  pisz($\"a {x + 1} b\")\n  k <- 2\n}");
        var parser = new Logomocja.Language.Parsing.Parser(
            new Logomocja.Language.Lexing.Lexer(reader)
        );

        var program = parser.ParseProgram();

        Assert.Equal(2, program.Main.Statements.Count);
        Assert.Equal(new SourcePosition(3, 3), program.Main.Statements[1].Position);
    }

    [Fact]
    public void OpeningFileManyTimesInLoop_WithUsing_DoesNotLeakHandles()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "start { x <- 1 }", Encoding.UTF8);

            for (int i = 0; i < 1000; i++)
            {
                using var reader = new StreamReader(path, Encoding.UTF8);
                var lexer = new Logomocja.Language.Lexing.Lexer(reader);
                while (lexer.NextToken().Type != TokenType.Eof) { }
            }

            using var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void OpeningFileManyTimesInLoop_WhenLexerThrows_DoesNotLeakHandles()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "start { @ }", Encoding.UTF8);

            for (int i = 0; i < 1000; i++)
            {
                Assert.Throws<LexerException>(() =>
                {
                    using var reader = new StreamReader(path, Encoding.UTF8);
                    var lexer = new Logomocja.Language.Lexing.Lexer(reader);
                    while (lexer.NextToken().Type != TokenType.Eof) { }
                });
            }

            using var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally
        {
            File.Delete(path);
        }
    }


    private sealed class TrackingReader(string text) : StringReader(text)
    {
        public bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }

    [Fact]
    public void Lexer_DoesNotDisposeReaderItDoesNotOwn()
    {
        var reader = new TrackingReader("x");
        var lexer = new Logomocja.Language.Lexing.Lexer(reader);

        while (lexer.NextToken().Type != TokenType.Eof) { }

        Assert.False(reader.IsDisposed);
    }

    [Fact]
    public void CallerUsing_DisposesReaderEvenWhenLexerThrows()
    {
        var reader = new TrackingReader("@");

        Assert.Throws<LexerException>(() =>
        {
            using (reader)
            {
                new Logomocja.Language.Lexing.Lexer(reader).NextToken();
            }
        });

        Assert.True(reader.IsDisposed);
    }

    [Fact]
    public void ManyLexers_ReadingSameFileConcurrently_ProduceIdenticalTokens()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, SampleProgram, Encoding.UTF8);
            List<Token> expected = Tokenize(SampleProgram);
            var failures = new ConcurrentBag<string>();

            Parallel.For(
                0,
                20,
                new ParallelOptions { MaxDegreeOfParallelism = 8 },
                _ =>
                {
                    using var stream = File.OpenRead(path);
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    var lexer = new Logomocja.Language.Lexing.Lexer(reader);

                    var actual = new List<Token>();
                    Token token;
                    do
                    {
                        token = lexer.NextToken();
                        actual.Add(token);
                    } while (token.Type != TokenType.Eof);

                    if (!expected.SequenceEqual(actual))
                    {
                        failures.Add("Tokeny z równoległego odczytu pliku różnią się od wzorca.");
                    }
                }
            );

            Assert.Empty(failures);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void StandardInputFlow_DoesNotDisposeNonOwnedConsoleStream()
    {
        var sharedStdin = new TrackingReader("start { x <- 1 }");

        for (int i = 0; i < 3; i++)
        {
            bool ownsReader = false;
            TextReader reader = sharedStdin;

            try
            {
                var lexer = new Logomocja.Language.Lexing.Lexer(reader);
                while (lexer.NextToken().Type != TokenType.Eof) { }
            }
            finally
            {
                if (ownsReader)
                {
                    reader.Dispose();
                }
            }

            Assert.False(sharedStdin.IsDisposed);
        }
    }

    [Fact]
    public void Constructor_WithNullReader_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Logomocja.Language.Lexing.Lexer(null!));
    }
}
