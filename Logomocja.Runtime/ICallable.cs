using Logomocja.Language.Lexing;

namespace Logomocja.Runtime;

public interface ICallable
{
    string Name { get; }

    IReadOnlyList<int> Arities { get; }

    object? Call(Interpreter interpreter, IReadOnlyList<object?> arguments, SourcePosition callPosition);
}

public sealed class BuiltinFunction(
    string name,
    IReadOnlyList<int> arities,
    Func<Interpreter, IReadOnlyList<object?>, SourcePosition, object?> implementation) : ICallable
{
    public BuiltinFunction(
        string name,
        int arity,
        Func<Interpreter, IReadOnlyList<object?>, SourcePosition, object?> implementation)
        : this(name, [arity], implementation)
    {
    }

    public string Name { get; } = name;
    public IReadOnlyList<int> Arities { get; } = arities;

    public object? Call(Interpreter interpreter, IReadOnlyList<object?> arguments, SourcePosition callPosition)
        => implementation(interpreter, arguments, callPosition);
}
