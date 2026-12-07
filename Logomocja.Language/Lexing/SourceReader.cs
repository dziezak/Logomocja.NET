namespace Logomocja.Language.Lexing;

//popraw linie
public sealed class SourceReader
{
    private readonly TextReader _reader;
    private int _line = 1;
    private int _column = 1;

    public SourceReader(TextReader reader)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    }

    public SourcePosition Position => new(_line, _column);

    public int Read()
    {
        int current = _reader.Read();
        if (current == -1)
        {
            return -1;
        }

        if (current == '\r')
        {
            if (_reader.Peek() == '\n')
            {
                _reader.Read();
            }

            _line++;
            _column = 1;
            return '\n';
        }

        if (current == '\n')
        {
            _line++;
            _column = 1;
            return '\n';
        }

        //tutaj rzutujemy
        _column++;
        return current;
    }
}

