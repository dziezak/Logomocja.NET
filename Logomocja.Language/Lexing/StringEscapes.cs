namespace Logomocja.Language.Lexing;

public static class StringEscapes
{
    public static char? TryResolve(char c) =>
        c switch
        {
            '"' => '"',
            '\\' => '\\',
            'r' => '\r',
            'n' => '\n',
            't' => '\t',
            '{' => '{',
            '}' => '}',
            _ => null,
        };

    public static bool IsValid(char escapeChar) => TryResolve(escapeChar) is not null;
}
