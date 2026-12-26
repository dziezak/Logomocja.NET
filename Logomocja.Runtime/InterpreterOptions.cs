namespace Logomocja.Runtime;

public sealed record InterpreterOptions(
    int MaxCallDepth = 1_000,
    int MaxTextLength = 10_000_000,
    int MaxDrawables = 1_000_000,
    int MaxFillPoints = 1_000_000,
    int MaxTurtles = 10_000,
    long MaxOutputLength = long.MaxValue)
{
    public static InterpreterOptions Default { get; } = new();
}
