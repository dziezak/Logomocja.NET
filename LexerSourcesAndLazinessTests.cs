using Logomocja.Language.Lexing;
using Logomocja.Tests.TestMocks;
using Xunit;

namespace Logomocja.Tests.Language.Lexer;

public sealed class LexerSourcesAndLazinessTests
{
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
}
