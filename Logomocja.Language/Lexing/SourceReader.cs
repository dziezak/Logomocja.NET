namespace Logomocja.Language.Lexing;

public sealed class SourceReader
{
    private readonly TextReader _reader;
    private int _line = 1;
    private int _column = 1;
    private bool _started;
    private bool _pendingNewLine;
    private bool _skipLf;

    public SourceReader(TextReader reader, SourcePosition? start = null)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        if (start is { } s)
        {
            _line = s.Line;
            _column = s.Column;
        }
    }

    public SourcePosition Position => new(_line, _column);
    public char Current { get; private set; }
    public bool IsAtEnd { get; private set; }

    public bool NextMove()
    {
        if (IsAtEnd)
        {
            return false;
        }

        int raw = _reader.Read();
        if (_skipLf)
        {
            _skipLf = false;
            if (raw == '\n')
            {
                raw = _reader.Read();
            }
        }

        AdvancePosition();

        if (raw == -1)
        {
            IsAtEnd = true;
            Current = '\0';
            return false;
        }

        _started = true;

        if (raw is '\r' or '\n')
        {
            _skipLf = raw == '\r';
            _pendingNewLine = true;
            Current = '\n';
            return true;
        }

        Current = (char)raw;
        return true;
    }

    private void AdvancePosition()
    {
        if (_pendingNewLine)
        {
            _line++;
            _column = 1;
            _pendingNewLine = false;
        }
        else if (_started)
        {
            _column++;
        }
    }
}
