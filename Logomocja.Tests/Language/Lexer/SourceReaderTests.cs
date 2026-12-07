using Logomocja.Language.Lexing;
using Logomocja.Tests.TestMocks;

namespace Logomocja.Tests.Language.Lexer;

public sealed class SourceReaderTests
{
    [Fact]
    public void EmptyInput_ImmediatelyReachesEndAtStartPosition()
    {
        using var textReader = new StringReader(string.Empty);
        var reader = new SourceReader(textReader);

        Assert.False(reader.IsAtEnd);
        Assert.Equal('\0', reader.Current);
        Assert.Equal(new SourcePosition(1, 1), reader.Position);

        Assert.False(reader.NextMove());
        Assert.True(reader.IsAtEnd);
        Assert.Equal('\0', reader.Current);
        Assert.Equal(new SourcePosition(1, 1), reader.Position);
    }

    [Fact]
    public void TracksColumnsSequentiallyWithinSingleLine()
    {
        using var textReader = new StringReader("abc");
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.Equal('a', reader.Current);
        Assert.Equal(new SourcePosition(1, 1), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('b', reader.Current);
        Assert.Equal(new SourcePosition(1, 2), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('c', reader.Current);
        Assert.Equal(new SourcePosition(1, 3), reader.Position);

        Assert.False(reader.NextMove());
        Assert.True(reader.IsAtEnd);
    }

    [Theory]
    [InlineData("a\nb")]
    [InlineData("a\r\nb")]
    [InlineData("a\rb")]
    public void NormalizesAllNewlineStylesAndAdvancesLineOnNextChar(string input)
    {
        using var textReader = new StringReader(input);
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.Equal('a', reader.Current);
        Assert.Equal(new SourcePosition(1, 1), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('\n', reader.Current);
        Assert.Equal(new SourcePosition(1, 2), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('b', reader.Current);
        Assert.Equal(new SourcePosition(2, 1), reader.Position);
    }

    [Fact]
    public void TrailingNewlineAtEndOfFile_DoesNotCreatePhantomNextLine()
    {
        using var textReader = new StringReader("a\n");
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.Equal(new SourcePosition(1, 2), reader.Position);

        Assert.False(reader.NextMove());
        Assert.True(reader.IsAtEnd);
        Assert.Equal(new SourcePosition(2, 1), reader.Position);
    }

    [Fact]
    public void MultipleConsecutiveNewlines_IncrementLineForEachNewline()
    {
        using var textReader = new StringReader("a\n\r\nb");
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.Equal(new SourcePosition(2, 1), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('b', reader.Current);
        Assert.Equal(new SourcePosition(3, 1), reader.Position);
    }

    [Fact]
    public void CarriageReturnWithoutLineFeed_PeeksLazilyWithoutConsumingFollowingChar()
    {
        var exploding = new ExplodingTextReader("a\rb", maxAllowedReads: 3);
        var reader = new SourceReader(exploding);

        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.Equal('\n', reader.Current);
        Assert.Equal(2, exploding.ReadsCount);
    }

    [Fact]
    public void Constructor_WithNullReader_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SourceReader(null!));
    }

    [Fact]
    public void NullCharInMiddleOfInput_PreservesColumnTracking()
    {
        using var textReader = new StringReader("a\0b");
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.Equal('a', reader.Current);
        Assert.Equal(new SourcePosition(1, 1), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('\0', reader.Current);
        Assert.False(reader.IsAtEnd);
        Assert.Equal(new SourcePosition(1, 2), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('b', reader.Current);
        Assert.Equal(new SourcePosition(1, 3), reader.Position);

        Assert.False(reader.NextMove());
        Assert.True(reader.IsAtEnd);
        Assert.Equal(new SourcePosition(1, 4), reader.Position);
    }

    [Theory]
    [InlineData("a\r", 2, 1)]
    [InlineData("\r\r", 3, 1)]
    [InlineData("\n\r", 3, 1)]
    [InlineData("\r\n\r\n", 3, 1)]
    public void EdgeCaseNewlineSequences_ProduceExpectedEofPosition(
        string input,
        int expectedEofLine,
        int expectedEofColumn
    )
    {
        using var textReader = new StringReader(input);
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }

        Assert.True(reader.IsAtEnd);
        Assert.Equal('\0', reader.Current);
        Assert.Equal(new SourcePosition(expectedEofLine, expectedEofColumn), reader.Position);
    }

    [Theory]
    [InlineData("abc", 1, 4)]
    [InlineData("a\n", 2, 1)]
    [InlineData("a\r\n", 2, 1)]
    public void PositionAtEndOfInput_ReflectsLocationAfterLastCharacter(
        string input,
        int expectedLine,
        int expectedColumn
    )
    {
        using var textReader = new StringReader(input);
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }

        Assert.Equal(new SourcePosition(expectedLine, expectedColumn), reader.Position);
    }

    [Fact]
    public void MultipleNextMoveCallsAfterEnd_ReturnFalseAndKeepSamePosition()
    {
        using var textReader = new StringReader("ab\n");
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }

        SourcePosition eofPosition = reader.Position;
        Assert.Equal(new SourcePosition(2, 1), eofPosition);

        for (int i = 0; i < 3; i++)
        {
            Assert.False(reader.NextMove());
            Assert.True(reader.IsAtEnd);
            Assert.Equal('\0', reader.Current);
            Assert.Equal(eofPosition, reader.Position);
        }
    }

    [Fact]
    public void TrailingCarriageReturnAtEof_DoesNotTriggerExtraRead()
    {
        var exploding = new ExplodingTextReader("a\r", maxAllowedReads: 3);
        var reader = new SourceReader(exploding);

        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.False(reader.NextMove());

        Assert.True(reader.IsAtEnd);
        Assert.Equal(2, exploding.ReadsCount);
    }

    [Fact]
    public void EndPosition_IsOneColumnAfterLastCharacter()
    {
        using var textReader = new StringReader("abc");
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }

        Assert.True(reader.IsAtEnd);
        Assert.Equal(new SourcePosition(1, 4), reader.Position);
    }

    [Theory]
    [InlineData("a\n")]
    [InlineData("a\r\n")]
    [InlineData("a\r")]
    public void EndPosition_AfterTrailingNewline_IsStartOfNextLine(string input)
    {
        using var textReader = new StringReader(input);
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }

        Assert.Equal(new SourcePosition(2, 1), reader.Position);
    }

    [Fact]
    public void NextMove_AfterEnd_IsIdempotent()
    {
        using var textReader = new StringReader("ab");
        var reader = new SourceReader(textReader);

        while (reader.NextMove()) { }
        SourcePosition endPosition = reader.Position;

        Assert.False(reader.NextMove());
        Assert.False(reader.NextMove());
        Assert.True(reader.IsAtEnd);
        Assert.Equal('\0', reader.Current);
        Assert.Equal(endPosition, reader.Position);
    }

    [Fact]
    public void NulCharacterInInput_DoesNotBreakColumnTracking()
    {
        using var textReader = new StringReader("a\0b");
        var reader = new SourceReader(textReader);

        Assert.True(reader.NextMove());
        Assert.True(reader.NextMove());
        Assert.Equal('\0', reader.Current);
        Assert.Equal(new SourcePosition(1, 2), reader.Position);

        Assert.True(reader.NextMove());
        Assert.Equal('b', reader.Current);
        Assert.Equal(new SourcePosition(1, 3), reader.Position);
    }

    [Theory]
    [InlineData("\r\r")]
    [InlineData("\n\r")]
    [InlineData("\r\n\r\n")]
    public void ConsecutiveNewlines_CountEachOnce(string input)
    {
        using var textReader = new StringReader(input);
        var reader = new SourceReader(textReader);

        int newlines = 0;
        while (reader.NextMove())
        {
            Assert.Equal('\n', reader.Current);
            newlines++;
        }

        Assert.Equal(2, newlines);
        Assert.Equal(new SourcePosition(3, 1), reader.Position);
    }

    [Fact]
    public void NullReader_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SourceReader(null!));
    }
}
