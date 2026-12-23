using System.Globalization;
using System.Text;
using Logomocja.Core;

namespace Logomocja.Cli;

public sealed class SvgRenderer : IRenderer
{
    private readonly StringBuilder _body = new();
    private readonly Color _background;
    private readonly int _width;
    private readonly int _height;

    public SvgRenderer(Color background, int width = 800, int height = 600)
    {
        _background = background;
        _width = width;
        _height = height;
    }

    public void DrawLine(Position a, Position b, Color c, float thickness)
    {
        _body.AppendLine(
            $"  <line x1=\"{Fmt(a.X)}\" y1=\"{Fmt(-a.Y)}\" x2=\"{Fmt(b.X)}\" y2=\"{Fmt(-b.Y)}\" " +
            $"stroke=\"{ToHex(c)}\" stroke-width=\"{Fmt(thickness)}\" stroke-linecap=\"round\" />");
    }

    public void DrawCircle(Position center, float radius, Color c, float thickness)
    {
        _body.AppendLine(
            $"  <circle cx=\"{Fmt(center.X)}\" cy=\"{Fmt(-center.Y)}\" r=\"{Fmt(radius)}\" " +
            $"fill=\"none\" stroke=\"{ToHex(c)}\" stroke-width=\"{Fmt(thickness)}\" />");
    }

    public void FillPolygon(IReadOnlyList<Position> pts, Color fill)
    {
        string points = string.Join(" ", pts.Select(p => $"{Fmt(p.X)},{Fmt(-p.Y)}"));
        _body.AppendLine($"  <polygon points=\"{points}\" fill=\"{ToHex(fill)}\" />");
    }

    public void FillCircle(Position center, float radius, Color fill)
    {
        _body.AppendLine(
            $"  <circle cx=\"{Fmt(center.X)}\" cy=\"{Fmt(-center.Y)}\" r=\"{Fmt(radius)}\" fill=\"{ToHex(fill)}\" />");
    }

    public void DrawTurtle(Position pos, float heading, Color c)
    {
        double rad = heading * Math.PI / 180.0;
        double sin = Math.Sin(rad);
        double cos = Math.Cos(rad);

        (double x, double y) Rot(double lx, double ly) =>
            (pos.X + lx * cos + ly * sin, -(pos.Y - lx * sin + ly * cos));

        var tip = Rot(0, 12);
        var left = Rot(-7, -8);
        var right = Rot(7, -8);

        _body.AppendLine(
            $"  <polygon points=\"{Fmt(tip.x)},{Fmt(tip.y)} {Fmt(left.x)},{Fmt(left.y)} {Fmt(right.x)},{Fmt(right.y)}\" " +
            $"fill=\"{ToHex(c)}\" fill-opacity=\"0.85\" />");
    }

    public string BuildSvg()
    {
        int halfW = _width / 2;
        int halfH = _height / 2;

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{_width}" height="{_height}" viewBox="{-halfW} {-halfH} {_width} {_height}">
              <rect x="{-halfW}" y="{-halfH}" width="{_width}" height="{_height}" fill="{ToHex(_background)}" />
            {_body}</svg>
            """;
    }

    private static string Fmt(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}