using System.Runtime.ExceptionServices;
using Logomocja.Core;
using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
using Logomocja.Language.Semantics;

namespace Logomocja.Runtime;

public enum RunStatus
{
    Success,
    ProgramError,
    InternalError,
}

public sealed record RunResult(RunStatus Status, string? ErrorMessage, bool Started);

public sealed class ProgramRunner(InterpreterOptions? options = null, int stackSize = ProgramRunner.DefaultStackSize)
{
    public const int DefaultStackSize = 256 * 1024 * 1024;
    private const string OutOfMemoryDescription = "Programowi zabrakło pamięci.";

    public RunResult Run(TextReader source, World world, TextWriter output) =>
        RunOnLargeStack(markStarted =>
        {
            IReadOnlyList<ICallable> builtins = BuiltinRegistry.Create();
            ProgramNode program = Parse(source);
            SemanticAnalyzer.Check(program, builtins.ToDictionary(b => b.Name, b => b.Arities));

            var interpreter = new Interpreter(world, output, builtins, options);
            markStarted();
            try
            {
                interpreter.Execute(program);
            }
            catch (OutOfMemoryException)
            {
                world.Reset();
                throw new RuntimeError(RuntimeErrorKind.Runtime, OutOfMemoryDescription, interpreter.CurrentPosition);
            }
        });

    public RunResult PrintTree(TextReader source, TextWriter output) =>
        RunOnLargeStack(_ => output.WriteLine(AstPrinter.Print(Parse(source))));

    private static ProgramNode Parse(TextReader source) => new Parser(new Lexer(source)).ParseProgram();

    private RunResult RunOnLargeStack(Action<Action> action)
    {
        RunResult? result = null;
        ExceptionDispatchInfo? ioFailure = null;

        var thread = new Thread(() =>
        {
            bool started = false;
            try
            {
                action(() => started = true);
                result = new RunResult(RunStatus.Success, null, started);
            }
            catch (Exception ex) when (ex is LexerException or ParserException or RuntimeError)
            {
                result = new RunResult(RunStatus.ProgramError, ex.Message, started);
            }
            catch (UserThrowException ex)
            {
                var error = new RuntimeError(
                    RuntimeErrorKind.Runtime,
                    $"Nieobsłużony błąd: {Interpreter.FormatValue(ex.Value)}",
                    ex.Position);
                result = new RunResult(RunStatus.ProgramError, error.Message, started);
            }
            catch (OutOfMemoryException)
            {
                result = new RunResult(RunStatus.ProgramError, $"Błąd wykonania: {OutOfMemoryDescription}", started);
            }
            catch (IOException ex)
            {
                ioFailure = ExceptionDispatchInfo.Capture(ex);
            }
            catch (Exception ex)
            {
                result = new RunResult(RunStatus.InternalError, $"Błąd wewnętrzny: {ex.Message}", started);
            }
        }, stackSize);

        thread.Start();
        thread.Join();

        ioFailure?.Throw();
        return result!;
    }
}
