using Logomocja.Language.Lexing;

namespace Logomocja.Runtime;

public interface ICallable
{
    string Name { get; }
    int Arity { get; }
    object? Call(Interpreter interpreter, IReadOnlyList<object?> arguments, SourcePosition callPosition);
}

public sealed class BuiltinFunction(
    string name,
    int arity,
    Func<Interpreter, IReadOnlyList<object?>, SourcePosition, object?> implementation) : ICallable
{
    public string Name { get; } = name;
    public int Arity { get; } = arity;

    public object? Call(Interpreter interpreter, IReadOnlyList<object?> arguments, SourcePosition callPosition)
        => implementation(interpreter, arguments, callPosition);
}