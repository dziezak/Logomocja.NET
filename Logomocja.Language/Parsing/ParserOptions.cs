namespace Logomocja.Language.Parsing;

public sealed record ParserOptions(int MaxNesting = 100)
{
    public static ParserOptions Default { get; } = new();
}
