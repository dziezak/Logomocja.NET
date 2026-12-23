using Logomocja.Language.Lexing;

namespace Logomocja.Runtime;

public enum RuntimeErrorKind
{
    Type,
    Runtime,
}

public sealed class RuntimeError(RuntimeErrorKind kind, string description, SourcePosition position)
    : Exception($"Błąd {(kind == RuntimeErrorKind.Type ? "typu" : "wykonania")} ({position}): {description}")
{
    public RuntimeErrorKind Kind { get; } = kind;
    public SourcePosition Position { get; } = position;
}

internal sealed class ReturnSignal(object? value) : Exception
{
    public object? Value { get; } = value;
}

internal sealed class BreakSignal : Exception;
internal sealed class ContinueSignal : Exception;

internal sealed class UserThrowException(object? value, SourcePosition position) : Exception
{
    public object? Value { get; } = value;
    public SourcePosition Position { get; } = position;
}
