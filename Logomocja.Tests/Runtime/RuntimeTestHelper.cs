using Logomocja.Core;
using Logomocja.Runtime;
using Logomocja.Tests.Core;

namespace Logomocja.Tests.Runtime;

internal sealed record ProgramRun(RunResult Result, string Output, World World)
{
    public TestRenderer Drawing { get; } = Render(World);

    private static TestRenderer Render(World world)
    {
        var renderer = new TestRenderer();
        world.Render(renderer);
        return renderer;
    }
}

internal static class RuntimeTestHelper
{
    public static ProgramRun Run(string source, ProgramRunner? runner = null)
    {
        var world = new World();
        var output = new StringWriter { NewLine = "\n" };
        RunResult result = (runner ?? new ProgramRunner()).Run(new StringReader(source), world, output);
        return new ProgramRun(result, output.ToString().TrimEnd('\n'), world);
    }

    public static ProgramRun RunOk(string source, ProgramRunner? runner = null)
    {
        ProgramRun run = Run(source, runner);
        Assert.Null(run.Result.ErrorMessage);
        Assert.Equal(RunStatus.Success, run.Result.Status);
        return run;
    }

    public static string OutputOf(string source) => RunOk(source).Output;

    public static string Eval(string expression) => OutputOf($"start {{ pisz({expression}) }}");

    public static ProgramRun RunFailing(string source, string expectedMessage, ProgramRunner? runner = null)
    {
        ProgramRun run = Run(source, runner);
        Assert.Equal(expectedMessage, run.Result.ErrorMessage);
        Assert.Equal(RunStatus.ProgramError, run.Result.Status);
        return run;
    }
}
