using System.Globalization;
using System.Xml.Linq;
using Logomocja.Cli;
using Logomocja.Core;

namespace Logomocja.Tests.Cli;

public sealed class SvgRendererTests
{
    private static readonly Color Red = new(255, 0, 0);

    private static List<XElement> Elements(Action<SvgRenderer> draw)
    {
        var renderer = new SvgRenderer(Color.Black);
        draw(renderer);
        return XDocument.Parse(renderer.BuildSvg()).Root!.Elements().Skip(1).ToList();
    }

    private static string? Attribute(XElement element, string name) => element.Attribute(name)?.Value;

    [Fact]
    public void EmptyDrawing_HasOnlyBackgroundWithOriginInTheMiddle()
    {
        XElement svg = XDocument.Parse(new SvgRenderer(Red, 200, 100).BuildSvg()).Root!;

        Assert.Equal("-100 -50 200 100", Attribute(svg, "viewBox"));
        Assert.Equal("#FF0000", Attribute(Assert.Single(svg.Elements()), "fill"));
    }

    [Fact]
    public void Line_HasFlippedYAxis()
    {
        XElement line = Assert.Single(Elements(r => r.DrawLine(new Position(1, 2), new Position(-3, -4.5f), Red, 1.5f)));

        Assert.Equal(
            ["1", "-2", "-3", "4.5", "#FF0000", "1.5"],
            new[] { "x1", "y1", "x2", "y2", "stroke", "stroke-width" }.Select(name => Attribute(line, name)));
    }

    [Fact]
    public void CircleAndPolygon_HaveFlippedYAxis()
    {
        List<XElement> elements = Elements(r =>
        {
            r.DrawCircle(new Position(1, 2), 5, Red, 1);
            r.FillPolygon([new Position(0, 1), new Position(0, 10), new Position(10, 10)], Red);
        });

        Assert.Equal(("1", "-2", "5"), (Attribute(elements[0], "cx"), Attribute(elements[0], "cy"), Attribute(elements[0], "r")));
        Assert.Equal("0,-1 0,-10 10,-10", Attribute(elements[1], "points"));
    }

    [Fact]
    public void Circle_IsOutlineAndFilledCircleHasNoOutline()
    {
        XElement outline = Assert.Single(Elements(r => r.DrawCircle(new Position(1, 2), 5, Red, 1)));
        XElement filled = Assert.Single(Elements(r => r.FillCircle(new Position(1, 2), 5, Red)));

        Assert.Equal("none", Attribute(outline, "fill"));
        Assert.Equal(
            ["1", "-2", "5", "#FF0000"],
            new[] { "cx", "cy", "r", "fill" }.Select(name => Attribute(filled, name)));
        Assert.Null(filled.Attribute("stroke"));
    }

    [Fact]
    public void Turtle_IsTrianglePointingAtItsHeading()
    {
        XElement up = Assert.Single(Elements(r => r.DrawTurtle(new Position(0, 0), 0, Red)));
        XElement right = Assert.Single(Elements(r => r.DrawTurtle(new Position(0, 0), 90, Red)));

        Assert.Equal("0,-12 -7,8 7,8", Attribute(up, "points"));
        Assert.StartsWith("12,", Attribute(right, "points"));
    }

    [Fact]
    public void Numbers_DoNotDependOnCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("pl-PL");
        try
        {
            XElement circle = Assert.Single(Elements(r => r.DrawCircle(new Position(0.5f, 0), 1.5f, Red, 1)));
            Assert.Equal(("0.5", "1.5"), (Attribute(circle, "cx"), Attribute(circle, "r")));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
