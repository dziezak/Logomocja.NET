using System.Globalization;
using Logomocja.Core;

namespace Logomocja.Cli;

public sealed class TextDumpRenderer(TextWriter output) : IRenderer
{
    public void DrawLine(Position a, Position b, Color c, float thickness) =>
        output.WriteLine($"LINE ({F(a.X)}, {F(a.Y)}) -> ({F(b.X)}, {F(b.Y)}) color=({c.R},{c.G},{c.B}) width={F(thickness)}");

    public void DrawCircle(Position center, float radius, Color c, float thickness) =>
        output.WriteLine($"CIRCLE ({F(center.X)}, {F(center.Y)}) r={F(radius)} color=({c.R},{c.G},{c.B}) width={F(thickness)}");

    public void FillPolygon(IReadOnlyList<Position> pts, Color fill)
    {
        string coords = string.Join(", ", pts.Select(p => $"({F(p.X)}, {F(p.Y)})"));
        output.WriteLine($"POLYGON [{coords}] fill=({fill.R},{fill.G},{fill.B})");
    }

    public void FillCircle(Position center, float radius, Color fill) =>
        output.WriteLine($"DISC ({F(center.X)}, {F(center.Y)}) r={F(radius)} fill=({fill.R},{fill.G},{fill.B})");

    public void DrawTurtle(Position pos, float heading, Color c) =>
        output.WriteLine($"TURTLE ({F(pos.X)}, {F(pos.Y)}) heading={F(heading)} color=({c.R},{c.G},{c.B})");

    private static string F(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);
}